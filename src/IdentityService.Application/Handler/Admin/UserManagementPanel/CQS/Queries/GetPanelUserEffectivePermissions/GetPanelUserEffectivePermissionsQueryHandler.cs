using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetPanelUserEffectivePermissions;

/// <summary>R6 — مجوزهای مؤثر کاربر با منبع هر مجوز (نقش یا استثنای کاربر) برای پر کردن چک‌باکس‌ها.</summary>
public sealed class GetPanelUserEffectivePermissionsQueryHandler(IPanelUserRepository users)
    : IBaseHandler<GetPanelUserEffectivePermissionsQuery, BaseMessageResponse<EffectivePermissionsDto>>
{
    public async Task<BaseMessageResponse<EffectivePermissionsDto>> Handle(
        GetPanelUserEffectivePermissionsQuery request, CancellationToken cancellationToken)
    {
        var user = await users.GetWithPermissionsAsync(request.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<EffectivePermissionsDto>();

        var fromRoles = user.PanelUserRoles
            .Where(a => a.Role.IsActive)
            .SelectMany(a => a.Role.RolePermissions
                .Where(rp => rp.Permission.IsActive)
                .Select(rp => new EffectiveGrantDto(
                    rp.Permission.Key, PermissionEffect.Allow, a.ScopeType, a.ScopeId, $"نقش: {a.Role.PersianTitle}")));

        var fromOverrides = user.PanelUserPermissions
            .Where(o => o.Permission.IsActive)
            .Select(o => new EffectiveGrantDto(
                o.Permission.Key, o.Effect, o.ScopeType, o.ScopeId, "استثنای کاربر"));

        var grants = fromRoles.Concat(fromOverrides)
            .OrderBy(g => g.Key).ThenBy(g => g.Effect)
            .ToList();

        return UserManagementResult.Ok(new EffectivePermissionsDto(user.PermissionVersion, grants));
    }
}
