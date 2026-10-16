using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.Authentication;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Entity;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetMe;

/// <summary>R3 — کاربر جاری، نقش‌ها و مجوزهای مؤثرش (فرانت با کلید مجوز دکمه‌ها را مخفی می‌کند).</summary>
public sealed class GetMeQueryHandler(ICurrentPanelUser currentUser, IUserManagementReadRepository read)
    : IBaseHandler<GetMeQuery, BaseMessageResponse<MeDto>>
{
    public async Task<BaseMessageResponse<MeDto>> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        var current = currentUser.Value;
        var user = await read.GetPanelUserAsync(current.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<MeDto>();

        var snapshot = current.Permissions.ToSnapshot();

        var permissions = snapshot.Grants
            .Where(g => g.Effect == PermissionEffect.Allow)
            .GroupBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => new MePermissionDto(g.Key, g.Select(x => new MeScopeDto(x.ScopeType, x.ScopeId)).ToList()))
            .OrderBy(p => p.Key)
            .ToList();

        var roles = user.Roles
            .Select(r => new MeRoleDto(r.RoleId, r.RoleTitle, r.ScopeType, r.ScopeId))
            .ToList();

        return UserManagementResult.Ok(new MeDto(
            user.Id, user.UserName, user.FullName, user.UserCode, user.BranchCode, user.BranchName, roles, permissions, snapshot.PermissionVersion));
    }
}
