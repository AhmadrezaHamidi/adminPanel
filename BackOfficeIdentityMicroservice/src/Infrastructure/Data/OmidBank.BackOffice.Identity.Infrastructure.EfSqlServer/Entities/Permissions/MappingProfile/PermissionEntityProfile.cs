using OmidBank.BackOffice.Identity.Core.Domain.Permissions;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Permissions.MappingProfile;

public static class PermissionEntityProfile
{
    public static Permission ToDomain(PermissionEntity entity) =>
        Permission.Reconstitute(
            entity.Id,
            entity.BusinessId,
            entity.Key,
            entity.Title,
            entity.EnTitle,
            entity.Url,
            entity.IconName,
            entity.ParentId,
            entity.Description,
            entity.IsInternal,
            (EPermissionStatus)entity.Status,
            entity.CreatedAt,
            entity.ModifiedAt);

    public static PermissionEntity ToEntity(Permission model)
    {
        var entity = new PermissionEntity { Id = model.Id, BusinessId = model.BusinessId };
        Apply(entity, model);
        return entity;
    }

    public static void Apply(PermissionEntity entity, Permission model)
    {
        entity.BusinessId = model.BusinessId;
        entity.Key = model.Key;
        entity.Title = model.Title;
        entity.EnTitle = model.EnTitle;
        entity.Url = model.Url;
        entity.IconName = model.IconName;
        entity.ParentId = model.ParentId;
        entity.Description = model.Description;
        entity.IsInternal = model.IsInternal;
        entity.Status = (int)model.Status;
        entity.CreatedAt = model.CreatedAt;
        entity.ModifiedAt = model.ModifiedAt;
    }
}
