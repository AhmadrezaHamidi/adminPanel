using OmidBank.BackOffice.Identity.Core.Domain.LoginThrottles;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.LoginThrottles.MappingProfile;

public static class LoginThrottleEntityProfile
{
    public static LoginThrottle ToDomain(LoginThrottleEntity entity) =>
        LoginThrottle.Reconstitute(
            entity.Id,
            entity.BusinessId,
            entity.UserName,
            entity.FailedCount,
            entity.FirstFailedAt,
            entity.LastFailedAt,
            entity.CreatedAt,
            entity.ModifiedAt);

    public static LoginThrottleEntity ToEntity(LoginThrottle model)
    {
        var entity = new LoginThrottleEntity { Id = model.Id, BusinessId = model.BusinessId };
        Apply(entity, model);
        return entity;
    }

    public static void Apply(LoginThrottleEntity entity, LoginThrottle model)
    {
        entity.BusinessId = model.BusinessId;
        entity.UserName = model.UserName;
        entity.FailedCount = model.FailedCount;
        entity.FirstFailedAt = model.FirstFailedAt;
        entity.LastFailedAt = model.LastFailedAt;
        entity.CreatedAt = model.CreatedAt;
        entity.ModifiedAt = model.ModifiedAt;
    }
}
