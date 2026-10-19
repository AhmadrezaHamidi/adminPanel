using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdatePanelUserPermissions;

/// <summary>
/// دسترسی جدا برای یک کاربر (US-A3): برای هر ردیف کاتالوگ «طبق نقش»، «اعطا» یا «سلب».
/// دامنه ندارد و در دامنهٔ خود کاربر اعمال می‌شود؛ دامنهٔ ارسالی فرم نادیده گرفته می‌شود.
/// </summary>
public sealed class UpdatePanelUserPermissionsCommandHandler(
    IPanelUserRepository users,
    IPermissionRepository permissions,
    LastAdminGuard lastAdminGuard,
    AccessChangeNotifier accessChanged,
    IUserManagementReadRepository read,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<UpdatePanelUserPermissionsCommand, BaseMessageResponse<PanelUserDetailsDto>>
{
    public async Task<BaseMessageResponse<PanelUserDetailsDto>> Handle(UpdatePanelUserPermissionsCommand request, CancellationToken cancellationToken)
    {
        var actor = currentUser.Value;
        var now = clock.GetUtcNow().UtcDateTime;

        var user = await users.GetForUpdateAsync(request.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<PanelUserDetailsDto>();

        if (request.Overrides.Select(o => o.PermissionId).Distinct().Count() != request.Overrides.Count)
            return UserManagementResult.Invalid<PanelUserDetailsDto>("یک مجوز دو بار آمده است.");

        var ids = request.Overrides.Select(o => o.PermissionId).ToList();
        var loaded = (await permissions.GetByIdsAsync(ids, cancellationToken)).ToDictionary(p => p.Id);
        if (loaded.Count != ids.Count)
            return UserManagementResult.Invalid<PanelUserDetailsDto>("بعضی از مجوزهای انتخاب‌شده وجود ندارند.");

        var potential = EffectivePermissions.Potential(user);
        if (GrantGuard.FindUncoveredGrant(actor.Permissions, potential) is { } uncovered)
            return UserManagementResult.Forbidden<PanelUserDetailsDto>($"این کاربر مجوز «{uncovered}» را دارد که شما ندارید؛ نمی‌توانید دسترسی‌اش را تغییر دهید.");

        // کاربر غیرفعال هم دامنه دارد (از نقش‌هایش)؛ اعطا در همان دامنه بررسی می‌شود
        var scope = potential.Scope;
        if (scope is null && request.Overrides.Any(o => o.Effect == PermissionEffect.Allow))
            return UserManagementResult.Invalid<PanelUserDetailsDto>("کاربر نقش فعالی ندارد؛ اول نقش او را تعیین کنید.");

        foreach (var o in request.Overrides.Where(o => o.Effect == PermissionEffect.Allow))
        {
            var menu = loaded[o.PermissionId];
            if (GrantGuard.FindUngrantable(actor.Permissions, [menu.PermissionKey!], scope!.Value) is not null)
                return UserManagementResult.Forbidden<PanelUserDetailsDto>(
                    $"شما مجوز «{menu.Title}» را در دامنهٔ {scope} ندارید و نمی‌توانید آن را اعطا کنید.");
        }

        var heldBefore = LastAdminGuard.HoldsGlobally(user);
        var before = user.PanelUserMenus.Select(p => new { PermissionId = p.PanelMenuId, p.Effect }).OrderBy(p => p.PermissionId).ToList();
        var changed = false;
        try
        {
            foreach (var existing in user.PanelUserMenus.Select(p => p.PanelMenuId).Where(id => !loaded.ContainsKey(id)).ToList())
                changed |= user.RemoveMenuOverride(existing);
            foreach (var o in request.Overrides)
                changed |= user.SetMenuOverride(loaded[o.PermissionId], o.Effect, actor.Id, now);
        }
        catch (IdentityDomainException ex)
        {
            return UserManagementResult.FromDomain<PanelUserDetailsDto>(ex);
        }
        if (!changed)
            return UserManagementResult.Ok((await read.GetPanelUserAsync(user.Id, cancellationToken))!);

        if (await lastAdminGuard.WouldRemoveLastAdminAsync(user.Id, heldBefore, LastAdminGuard.HoldsGlobally(user), cancellationToken))
            return UserManagementResult.Forbidden<PanelUserDetailsDto>(LastAdminGuard.Message);

        await audit.RecordAsync(SecurityAuditActions.UserOverridesChanged, "PanelUser", user.Id.ToString(), before,
            request.Overrides.Select(o => new { o.PermissionId, o.Effect }).OrderBy(p => p.PermissionId).ToList(), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        accessChanged.Changed([user.Id]);
        return UserManagementResult.Ok((await read.GetPanelUserAsync(user.Id, cancellationToken))!);
    }
}
