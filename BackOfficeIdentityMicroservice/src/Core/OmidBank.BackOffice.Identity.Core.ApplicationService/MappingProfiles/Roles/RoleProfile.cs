using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.MappingProfiles.Roles;

public static class RoleProfile
{
    public static RoleDetailResponse ToDetail(Role role, IReadOnlyList<string> userNames) => new()
    {
        Id = role.BusinessId,
        Kind = role.Kind,
        PersianTitle = role.PersianTitle,
        Title = role.Title,
        Description = role.Description,
        Scope = role.Scope,
        Status = role.Status,
        CreatedByUserId = role.CreatedByUserId,
        CreatedAt = role.CreatedAt,
        ModifiedAt = role.ModifiedAt,
        PermissionIds = role.Permissions.Select(permission => permission.PermissionId).ToList(),
        UserNames = userNames
    };
}
