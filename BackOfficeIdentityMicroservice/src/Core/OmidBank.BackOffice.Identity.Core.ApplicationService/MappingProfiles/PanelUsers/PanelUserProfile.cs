using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Models;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.MappingProfiles.PanelUsers;

public static class PanelUserProfile
{
    /// <param name="roles">The user's roles and groups, for their titles; a missing one is left out.</param>
    public static PanelUserResponse ToResponse(PanelUser user, IReadOnlyCollection<Role> roles) => new()
    {
        Id = user.Id,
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
        TemporaryPasswordExpiresAt = user.MustChangePassword ? user.TemporaryPasswordExpiresAt : null,
        LastLoginAt = user.LastLoginAt,
        Roles = user.Roles
            .Join(roles, membership => membership.RoleId, role => role.Id, (membership, role) => new PanelUserRoleModel
            {
                RoleId = role.Id,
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
