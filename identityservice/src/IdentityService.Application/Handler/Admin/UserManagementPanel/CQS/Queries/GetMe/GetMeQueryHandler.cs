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

        // Denyها اعمال می‌شوند تا فرانت دکمه‌ای را که سرور با 403 رد می‌کند نشان ندهد (A3.4)
        var permissions = current.Permissions.ForClient()
            .Select(p => new MePermissionDto(p.Key, p.Value.Select(s => new MeScopeDto(s.Type, s.Id)).ToList()))
            .OrderBy(p => p.Key)
            .ToList();

        var roles = user.Roles
            .Select(r => new MeRoleDto(r.RoleId, r.RoleTitle, r.ScopeType, r.ScopeId))
            .ToList();

        return UserManagementResult.Ok(new MeDto(
            user.Id, user.UserName, user.FullName, user.UserCode, user.BranchCode, user.BranchName, roles, permissions, current.Permissions.PermissionVersion));
    }
}
