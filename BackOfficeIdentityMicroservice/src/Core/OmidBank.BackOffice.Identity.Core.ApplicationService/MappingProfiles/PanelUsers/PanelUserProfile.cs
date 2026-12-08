using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;
using OmidBank.AdminPanel.Core.Domain.Roles;

namespace OmidBank.AdminPanel.Core.ApplicationService.MappingProfiles.PanelUsers;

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
        BranchCode = user.BranchCode?.Value,
        BranchName = user.BranchName,
        CompanyId = user.CompanyId?.Value,
        ApplicationId = user.ApplicationId,
        Status = user.Status,
        MustChangePassword = user.MustChangePassword,
        LastLoginAt = user.LastLoginAt,
        Roles = user.Roles
            .Join(roles, membership => membership.RoleId, role => role.BusinessId, (membership, role) => new PanelUserRoleModel
            {
                RoleId = role.BusinessId,
                PersianTitle = role.PersianTitle,
                Kind = role.Kind,
                Scope = role.Scope,
                ValidUntil = membership.ValidUntil
            })
            .ToList(),
        CreatedAt = user.CreatedAt,
        ModifiedAt = user.ModifiedAt
    };

    public static PanelUserDetails ToDetails(string? fullName, string? email, string? userCode, string? branchCode, string? branchName) =>
        new(fullName, email, userCode, branchCode, branchName);
}
