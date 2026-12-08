using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Response;
using OmidBank.AdminPanel.Core.Domain.Permissions;

namespace OmidBank.AdminPanel.Core.ApplicationService.MappingProfiles.Permissions;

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
