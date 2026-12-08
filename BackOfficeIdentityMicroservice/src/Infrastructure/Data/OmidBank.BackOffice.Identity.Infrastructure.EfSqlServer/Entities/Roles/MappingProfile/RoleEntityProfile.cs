using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Roles.MappingProfile;

public static class RoleEntityProfile
{
    public static Role ToDomain(RoleEntity entity) =>
        Role.Reconstitute(
            entity.Id,
            entity.BusinessId,
            (ERoleKind)entity.Kind,
            entity.PersianTitle,
            entity.Title,
            entity.Description,
            (ERoleScope)entity.Scope,
            (ERoleStatus)entity.Status,
            entity.CreatedByUserId,
            entity.CreatedAt,
            entity.ModifiedAt,
            entity.Permissions.Select(row => RolePermission.Reconstitute(row.Id, row.PermissionId)));

    public static RoleEntity ToEntity(Role model)
    {
        var entity = new RoleEntity { Id = model.Id, BusinessId = model.BusinessId };
        Apply(entity, model);
        return entity;
    }

    public static void Apply(RoleEntity entity, Role model)
    {
        entity.BusinessId = model.BusinessId;
        entity.Kind = (int)model.Kind;
        entity.PersianTitle = model.PersianTitle;
        entity.Title = model.Title;
        entity.Description = model.Description;
        entity.Scope = (int)model.Scope;
        entity.Status = (int)model.Status;
        entity.CreatedByUserId = model.CreatedByUserId;
        entity.CreatedAt = model.CreatedAt;
        entity.ModifiedAt = model.ModifiedAt;

        entity.Permissions.RemoveAll(row => !model.Grants(row.PermissionId));
        foreach (var granted in model.Permissions.Where(current => entity.Permissions.All(row => row.PermissionId != current.PermissionId)))
            entity.Permissions.Add(new RolePermissionEntity { PermissionId = granted.PermissionId });
    }
}
