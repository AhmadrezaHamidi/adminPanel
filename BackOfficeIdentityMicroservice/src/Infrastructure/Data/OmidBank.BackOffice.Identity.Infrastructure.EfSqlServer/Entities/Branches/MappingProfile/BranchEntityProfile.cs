using OmidBank.BackOffice.Identity.Core.Domain.Branches;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Branches.MappingProfile;

public static class BranchEntityProfile
{
    public static Branch ToDomain(BranchEntity entity) =>
        Branch.Reconstitute(entity.BusinessId, entity.Code, entity.Title, entity.IsActive,
            entity.CreatedAt, entity.ModifiedAt);

    public static BranchEntity ToEntity(Branch model)
    {
        var entity = new BranchEntity { BusinessId = model.Id };
        Apply(entity, model);
        return entity;
    }

    public static void Apply(BranchEntity entity, Branch model)
    {
        entity.BusinessId = model.Id;
        entity.Code = model.Code.Value;
        entity.Title = model.Title;
        entity.IsActive = model.IsActive;
        entity.CreatedAt = model.CreatedAt;
        entity.ModifiedAt = model.ModifiedAt;
    }
}
