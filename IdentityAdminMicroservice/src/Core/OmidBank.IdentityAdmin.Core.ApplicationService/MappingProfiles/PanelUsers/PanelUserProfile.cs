using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;
using OmidBank.IdentityAdmin.Core.Domain.Roles;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.MappingProfiles.PanelUsers;

public static class PanelUserProfile
{
    /// <param name="roles">The user's roles and groups, for their titles; a missing one is left out.</param>
    public static PanelUserResponse ToResponse(PanelUser user, IReadOnlyCollection<Role> roles) => new()
    {
        Id = user.BusinessId,
        UserName = user.UserName.Value,
        FullName = user.FullName,
        NationalCode = user.NationalCode.Value,
        MobileNumber = user.Mobile.Value,
        Email = user.Email?.Value,
        UserCode = user.UserCode,
        BranchCode = user.BranchCode,
        BranchName = user.BranchName,
        CompanyId = user.CompanyId,
        Status = user.Status,
        MustChangePassword = user.MustChangePassword,
        LastLoginAt = user.LastLoginAt,
        Roles = user.Roles
            .Join(roles, membership => membership.RoleId, role => role.BusinessId, (_, role) => new PanelUserRoleModel
            {
                RoleId = role.BusinessId,
                PersianTitle = role.PersianTitle,
                Kind = role.Kind,
                Scope = role.Scope
            })
            .ToList(),
        CreatedAt = user.CreatedAt,
        ModifiedAt = user.ModifiedAt
    };

    public static PanelUserDetails ToDetails(string? fullName, string? email, string? userCode, string? branchCode, string? branchName) =>
        new(fullName, email, userCode, branchCode, branchName);
}
