using OmidBank.BackOffice.Identity.Core.Domain.OtpThrottles;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.OtpThrottles.MappingProfile;

public static class OtpThrottleEntityProfile
{
    public static OtpThrottle ToDomain(OtpThrottleEntity entity) =>
        OtpThrottle.Reconstitute(
            entity.BusinessId,
            entity.PanelUserId,
            entity.WrongCodes,
            entity.WindowStartedAt,
            entity.LockedUntil,
            entity.SmsDay,
            entity.SmsSent,
            entity.CreatedAt,
            entity.ModifiedAt);

    public static OtpThrottleEntity ToEntity(OtpThrottle model)
    {
        var entity = new OtpThrottleEntity { BusinessId = model.Id };
        Apply(entity, model);
        return entity;
    }

    public static void Apply(OtpThrottleEntity entity, OtpThrottle model)
    {
        entity.BusinessId = model.Id;
        entity.PanelUserId = model.PanelUserId;
        entity.WrongCodes = model.WrongCodes;
        entity.WindowStartedAt = model.WindowStartedAt;
        entity.LockedUntil = model.LockedUntil;
        entity.SmsDay = model.SmsDay;
        entity.SmsSent = model.SmsSent;
        entity.CreatedAt = model.CreatedAt;
        entity.ModifiedAt = model.ModifiedAt;
    }
}
