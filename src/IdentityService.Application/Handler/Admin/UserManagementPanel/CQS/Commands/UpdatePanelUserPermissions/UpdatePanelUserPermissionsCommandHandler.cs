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
/// R6، R9 — جایگزینی کامل استثناهای مجوز کاربر (اعطا/سلب، دامنه‌دار). کاربر فوراً خارج می‌شود.
/// اعطا (Allow) فقط وقتی مجاز است که خود ویرایشگر همان مجوز را در همان دامنه داشته باشد.
/// </summary>
public sealed class UpdatePanelUserPermissionsCommandHandler(
    IPanelUserRepository users,
    IPermissionRepository permissions,
    LastAdminGuard lastAdminGuard,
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

        if (!RowVersionGuard.Matches(user.RowVersion, request.RowVersion))
            return UserManagementResult.Conflict<PanelUserDetailsDto>(UserManagementResult.ConcurrencyMessage);

        var ids = request.Overrides.Select(o => o.PermissionId).Distinct().ToList();
        var loaded = (await permissions.GetByIdsAsync(ids, cancellationToken)).ToDictionary(p => p.Id);
        if (loaded.Count != ids.Count)
            return UserManagementResult.Invalid<PanelUserDetailsDto>("بعضی از مجوزهای انتخاب‌شده وجود ندارند.");

        // ورودی ← (مجوز، اثر، دامنه) + ضد ارتقا
        var target = new List<(PermissionEntity Permission, PermissionEffect Effect, AccessScope Scope)>();
        foreach (var o in request.Overrides)
        {
            AccessScope scope;
            try { scope = AccessScope.From(o.Scope.ScopeType, o.Scope.ScopeId); }
            catch (IdentityDomainException ex) { return UserManagementResult.FromDomain<PanelUserDetailsDto>(ex); }

            var permission = loaded[o.PermissionId];
            if (target.Any(t => t.Permission.Id == permission.Id && t.Scope == scope))
                return UserManagementResult.Invalid<PanelUserDetailsDto>($"مجوز «{permission.Title}» با دامنهٔ {scope} دو بار آمده است.");

            if (o.Effect == PermissionEffect.Allow &&
                GrantGuard.FindUngrantable(actor.Permissions, [permission.Key], scope) is not null)
                return UserManagementResult.Forbidden<PanelUserDetailsDto>(
                    $"شما مجوز «{permission.Title}» را در دامنهٔ {scope} ندارید و نمی‌توانید آن را اعطا کنید.");

            target.Add((permission, o.Effect, scope));
        }

        var heldBefore = LastAdminGuard.HoldsGlobally(user);
        var before = user.PanelUserPermissions
            .Select(p => new { p.PermissionId, p.Effect, Scope = p.Scope.ToString() }).ToList();

        try
        {
            foreach (var existing in user.PanelUserPermissions.ToList())
                if (!target.Any(t => t.Permission.Id == existing.PermissionId && t.Scope == existing.Scope))
                    user.RemovePermissionOverride(existing.PermissionId, existing.Scope, actor.Id, now);

            foreach (var (permission, effect, scope) in target)
                user.SetPermissionOverride(permission, effect, scope, actor.Id, now);
        }
        catch (IdentityDomainException ex)
        {
            return UserManagementResult.FromDomain<PanelUserDetailsDto>(ex);
        }

        if (await lastAdminGuard.WouldRemoveLastAdminAsync(user.Id, heldBefore, LastAdminGuard.HoldsGlobally(user), cancellationToken))
            return UserManagementResult.Forbidden<PanelUserDetailsDto>(LastAdminGuard.Message);

        await audit.RecordAsync(SecurityAuditActions.UserOverridesChanged, "PanelUser", user.Id.ToString(), before,
            target.Select(t => new { PermissionId = t.Permission.Id, t.Effect, Scope = t.Scope.ToString() }).ToList(),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserManagementResult.Ok((await read.GetPanelUserAsync(user.Id, cancellationToken))!);
    }
}
