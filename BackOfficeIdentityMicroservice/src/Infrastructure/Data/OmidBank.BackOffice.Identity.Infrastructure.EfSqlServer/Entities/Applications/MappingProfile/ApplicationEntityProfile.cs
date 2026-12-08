using OmidBank.BackOffice.Identity.Core.Domain.Applications;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Applications.MappingProfile;

public static class ApplicationEntityProfile
{
    public static Application ToDomain(ApplicationEntity entity) =>
        Application.Reconstitute(entity.Id, entity.BusinessId, entity.ApplicationName, entity.Title, entity.IsActive,
            entity.CreatedAt, entity.ModifiedAt);

    public static ApplicationEntity ToEntity(Application model)
    {
        var entity = new ApplicationEntity { Id = model.Id, BusinessId = model.BusinessId };
        Apply(entity, model);
        return entity;
    }

    public static void Apply(ApplicationEntity entity, Application model)
    {
        entity.BusinessId = model.BusinessId;
        entity.ApplicationName = model.Name;
        entity.Title = model.Title;
        entity.IsActive = model.IsActive;
        entity.CreatedAt = model.CreatedAt;
        entity.ModifiedAt = model.ModifiedAt;
    }
}
