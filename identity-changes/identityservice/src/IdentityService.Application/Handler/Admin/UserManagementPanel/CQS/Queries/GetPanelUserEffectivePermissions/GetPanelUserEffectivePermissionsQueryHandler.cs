using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetPanelUserEffectivePermissions;

/// <summary>R6 — مجوزهای کاربر با منبع هر مجوز (نقش یا دسترسی جدای کاربر)، همه در دامنهٔ خود کاربر.</summary>
public sealed class GetPanelUserEffectivePermissionsQueryHandler(IPanelUserRepository users)
    : IBaseHandler<GetPanelUserEffectivePermissionsQuery, BaseMessageResponse<EffectivePermissionsDto>>
{
    public async Task<BaseMessageResponse<EffectivePermissionsDto>> Handle(
        GetPanelUserEffectivePermissionsQuery request, CancellationToken cancellationToken)
    {
        var user = await users.GetWithPermissionsAsync(request.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<EffectivePermissionsDto>();

        var scope = EffectivePermissions.Build(user).Scope;
        if (scope is null)
            return UserManagementResult.Ok(new EffectivePermissionsDto(null, null, []));

        var fromRoles = user.PanelUserRoles
            .Where(a => a.Role.IsActive)
            .SelectMany(a => a.Role.RolePanelMenus
                .Where(rm => rm.PanelMenu.IsGrantable)
                .Select(rm => new EffectiveGrantDto(
                    rm.PanelMenu.PermissionKey!, PermissionEffect.Allow, scope.Value.Type, scope.Value.Id, $"نقش: {a.Role.PersianTitle}")));
        var fromOverrides = user.PanelUserMenus
            .Where(o => o.PanelMenu.PermissionKey is not null)
            .Select(o => new EffectiveGrantDto(
                o.PanelMenu.PermissionKey!, o.Effect, scope.Value.Type, scope.Value.Id, "دسترسی جدای کاربر"));

        var grants = fromRoles.Concat(fromOverrides)
            .OrderBy(g => g.Key).ThenBy(g => g.Effect)
            .ToList();
        return UserManagementResult.Ok(new EffectivePermissionsDto(scope.Value.Type, scope.Value.Id, grants));
    }
}
