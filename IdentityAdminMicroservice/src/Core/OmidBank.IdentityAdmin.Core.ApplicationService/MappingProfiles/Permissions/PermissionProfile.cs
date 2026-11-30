using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Response;
using OmidBank.IdentityAdmin.Core.Domain.Permissions;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.MappingProfiles.Permissions;

public static class PermissionProfile
{
    public static PermissionResponse ToResponse(Permission permission) => new()
    {
        Id = permission.BusinessId,
        Key = permission.Key,
        Title = permission.Title,
        EnTitle = permission.EnTitle,
        Url = permission.Url,
        IconName = permission.IconName,
        ParentId = permission.ParentId,
        Description = permission.Description,
        IsInternal = permission.IsInternal,
        Status = permission.Status,
        CreatedAt = permission.CreatedAt,
        ModifiedAt = permission.ModifiedAt
    };
}
