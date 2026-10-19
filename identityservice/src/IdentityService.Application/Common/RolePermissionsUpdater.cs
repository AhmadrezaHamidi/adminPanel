using IdentityService.Application.Authorization;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;

namespace IdentityService.Application.Common;

/// <summary>
/// تغییر مجوزهای یک نقش (ردیف‌های RolePanelMenu)، مشترک بین «ویرایش مجوزهای نقش» و «ذخیرهٔ ماتریس».
/// فقط ردیف‌های کاتالوگ (PanelMenu با PermissionKey) عوض می‌شوند؛ منوهای بدون کلید روی نقش می‌مانند.
/// اول همه اعتبارسنجی می‌شوند، بعد اعمال؛ تا ذخیرهٔ ماتریس یا همه را ثبت کند یا هیچ را.
/// </summary>
public sealed class RolePermissionsUpdater(
    IPanelRoleRepository roles,
    IPermissionRepository permissions,
    IPanelUserRepository users,
    LastAdminGuard lastAdminGuard,
    AccessChangeNotifier accessChanged,
    ISecurityAudit audit)
{
    public enum Failure { None, NotFound, Invalid, Forbidden }

    public sealed record Plan(RoleEntity Role, IReadOnlyList<PanelMenuEntity> Selected, IReadOnlyList<int> BeforeIds, IReadOnlyList<int> AfterIds);

    public sealed record Validation(Plan? Plan, Failure Failure, string? Message);

    public async Task<Validation> ValidateAsync(int roleId, PanelRoleKind kind, IReadOnlyList<int> permissionIds,
        CurrentPanelUser actor, CancellationToken ct)
    {
        var role = await roles.GetForUpdateAsync(roleId, (int)kind, ct);
        if (role is null)
            return new(null, Failure.NotFound, $"نقش {roleId} یافت نشد.");

        var ids = permissionIds.Distinct().ToList();
        var selected = await permissions.GetByIdsAsync(ids, ct);
        if (selected.Count != ids.Count)
            return new(null, Failure.Invalid, $"«{role.PersianTitle}»: بعضی از مجوزهای انتخاب‌شده وجود ندارند.");
        var inactive = selected.FirstOrDefault(p => !p.IsActive);
        if (inactive is not null)
            return new(null, Failure.Invalid, $"«{role.PersianTitle}»: مجوز «{inactive.Title}» غیرفعال است.");

        var before = role.RolePanelMenus.Where(rm => rm.PanelMenu?.PermissionKey is not null).ToList();
        var beforeIds = before.Select(rm => rm.PanelMenuId).OrderBy(x => x).ToList();

        // نقش در هر دامنه‌ای انتساب می‌شود؛ پس افزودن کلید به نقش، داشتن سراسری همان کلید را لازم دارد
        var notOwned = selected.Where(p => !beforeIds.Contains(p.Id)).FirstOrDefault(p => !actor.Permissions.Can(p.PermissionKey!, ResourceScope.None));
        if (notOwned is not null)
            return new(null, Failure.Forbidden,
                $"«{role.PersianTitle}»: شما مجوز «{notOwned.Title}» را ندارید و نمی‌توانید آن را به نقش بدهید.");

        if (before.Any(rm => string.Equals(rm.PanelMenu.PermissionKey, LastAdminGuard.GuardKey, StringComparison.OrdinalIgnoreCase) && !ids.Contains(rm.PanelMenuId)) &&
            await lastAdminGuard.WouldRemoveLastAdminViaRoleAsync(role.Id, ct))
            return new(null, Failure.Forbidden, $"«{role.PersianTitle}»: {LastAdminGuard.Message}");

        return new(new Plan(role, selected, beforeIds, ids.OrderBy(x => x).ToList()), Failure.None, null);
    }

    /// <returns>true اگر چیزی عوض شد (و SaveChanges لازم است).</returns>
    public async Task<bool> ApplyAsync(Plan plan, CancellationToken ct)
    {
        if (!plan.Role.SetMenus(plan.Selected))
            return false;

        accessChanged.Changed(await users.GetUserIdsByRoleAsync(plan.Role.Id, ct));
        await audit.RecordAsync(SecurityAuditActions.RolePermissionsChanged, "Role", plan.Role.Id.ToString(),
            new { PermissionIds = plan.BeforeIds }, new { PermissionIds = plan.AfterIds }, ct);
        return true;
    }
}

public static class RolePermissionsResult
{
    public static OmidBank.Common.Base.Shared.BaseMessageResponse<T> From<T>(RolePermissionsUpdater.Validation v) => v.Failure switch
    {
        RolePermissionsUpdater.Failure.NotFound => UserManagementResult.NotFound<T>(v.Message!),
        RolePermissionsUpdater.Failure.Forbidden => UserManagementResult.Forbidden<T>(v.Message!),
        _ => UserManagementResult.Invalid<T>(v.Message!),
    };
}
