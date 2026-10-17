using IdentityService.Application.Authorization;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;

namespace IdentityService.Application.Common;

/// <summary>
/// قواعد مشترک «جایگزینی مجوزهای نقش» برای ویرایش یک نقش و ذخیرهٔ گروهی ماتریس.
/// دو مرحله: اول همهٔ ورودی‌ها اعتبارسنجی می‌شوند (بدون هیچ تغییری)، بعد اعمال.
/// پس در ذخیرهٔ گروهی یا همهٔ نقش‌ها عوض می‌شوند یا هیچ‌کدام.
/// </summary>
public sealed class RolePermissionsUpdater(
    IPanelRoleRepository roles,
    IPermissionRepository permissions,
    IPanelUserRepository users,
    ISecurityAudit audit)
{
    public enum Failure { None, NotFound, Conflict, Invalid, Forbidden }

    /// <summary>یک تغییرِ اعتبارسنجی‌شده و آمادهٔ اعمال.</summary>
    public sealed record Plan(RoleEntity Role, IReadOnlyList<PermissionEntity> Selected, IReadOnlyList<int> BeforeIds, IReadOnlyList<int> AfterIds);

    public sealed record Validation(Plan? Plan, Failure Failure, string? Message);

    public async Task<Validation> ValidateAsync(int roleId, PanelRoleKind kind, IReadOnlyList<int> permissionIds,
        string? rowVersion, CurrentPanelUser actor, CancellationToken ct)
    {
        var role = await roles.GetForUpdateAsync(roleId, (int)kind, ct);
        if (role is null)
            return new(null, Failure.NotFound, $"نقش {roleId} یافت نشد.");

        if (!RowVersionGuard.Matches(role.RowVersion, rowVersion))
            return new(null, Failure.Conflict, $"«{role.PersianTitle}»: {UserManagementResult.ConcurrencyMessage}");

        var ids = permissionIds.Distinct().ToList();
        var selected = await permissions.GetByIdsAsync(ids, ct);
        if (selected.Count != ids.Count)
            return new(null, Failure.Invalid, $"«{role.PersianTitle}»: بعضی از مجوزهای انتخاب‌شده وجود ندارند.");

        var inactive = selected.FirstOrDefault(p => !p.IsActive);
        if (inactive is not null)
            return new(null, Failure.Invalid, $"«{role.PersianTitle}»: مجوز «{inactive.Title}» غیرفعال است.");

        var beforeIds = role.RolePermissions.Select(rp => rp.PermissionId).OrderBy(x => x).ToList();

        // ضد ارتقا: فقط مجوزهایی که خودش دارد را می‌تواند اضافه کند (برداشتن آزاد است)
        var notOwned = selected.Where(p => !beforeIds.Contains(p.Id)).FirstOrDefault(p => !actor.Permissions.HasAnywhere(p.Key));
        if (notOwned is not null)
            return new(null, Failure.Forbidden,
                $"«{role.PersianTitle}»: شما مجوز «{notOwned.Title}» را ندارید و نمی‌توانید آن را به نقش بدهید.");

        // نقش سیستمی نباید مجوز «انتساب نقش» را از دست بدهد (وگرنه ممکن است هیچ ادمینی نماند)
        if (role.IsSystem && role.RolePermissions.Any(rp => rp.Permission?.Key == LastAdminGuard.GuardKey && !ids.Contains(rp.PermissionId)))
            return new(null, Failure.Forbidden, $"«{role.PersianTitle}»: {LastAdminGuard.Message}");

        return new(new Plan(role, selected, beforeIds, ids.OrderBy(x => x).ToList()), Failure.None, null);
    }

    /// <summary>
    /// اعمال یک Plan. true یعنی چیزی عوض شد (و لاگ ثبت شد). SaveChanges با فراخواننده است
    /// و بعد از آن باید <see cref="InvalidateSessionsAsync"/> صدا زده شود (نه قبل از آن).
    /// </summary>
    public async Task<bool> ApplyAsync(Plan plan, int actorId, DateTime now, CancellationToken ct)
    {
        if (!plan.Role.SetPermissions(plan.Selected, actorId, now))
            return false;

        await audit.RecordAsync(SecurityAuditActions.RolePermissionsChanged, "Role", plan.Role.Id.ToString(),
            new { PermissionIds = plan.BeforeIds }, new { PermissionIds = plan.AfterIds }, ct);
        return true;
    }

    /// <summary>
    /// بعد از SaveChanges موفق: PermissionVersion همهٔ کاربران نقش‌های تغییرکرده را بالا می‌برد.
    /// ⚠ قبل از commit نباید صدا زده شود: BumpPermissionVersionAsync بیرون از تراکنش SaveChanges اجرا می‌شود
    /// و درخواستی که در فاصله برسد مجوزهای قدیمی را زیر کلید نسخهٔ جدید کش می‌کند (تا یک روز می‌ماند).
    /// CancellationToken.None: قطع اتصال کلاینت بعد از commit نباید ابطال نشست‌ها را حذف کند.
    /// </summary>
    public async Task InvalidateSessionsAsync(IEnumerable<Plan> applied, DateTime now)
    {
        foreach (var plan in applied)
        {
            var affected = await users.GetUserIdsByRoleAsync(plan.Role.Id, CancellationToken.None);
            await users.BumpPermissionVersionAsync(affected, now, CancellationToken.None);
        }
    }
}

/// <summary>تبدیل خطای اعتبارسنجی به پاسخ استاندارد.</summary>
public static class RolePermissionsResult
{
    public static OmidBank.Common.Base.Shared.BaseMessageResponse<T> From<T>(RolePermissionsUpdater.Validation v) => v.Failure switch
    {
        RolePermissionsUpdater.Failure.NotFound => UserManagementResult.NotFound<T>(v.Message!),
        RolePermissionsUpdater.Failure.Conflict => UserManagementResult.Conflict<T>(v.Message!),
        RolePermissionsUpdater.Failure.Forbidden => UserManagementResult.Forbidden<T>(v.Message!),
        _ => UserManagementResult.Invalid<T>(v.Message!),
    };
}
