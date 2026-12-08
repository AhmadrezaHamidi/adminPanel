using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.LoginChallenges.MappingProfile;

public static class LoginChallengeEntityProfile
{
    public static LoginChallenge ToDomain(LoginChallengeEntity entity) =>
        LoginChallenge.Reconstitute(
            entity.Id,
            entity.BusinessId,
            entity.PanelUserId,
            Msisdn.Reconstitute(entity.Mobile),
            DeviceFingerprint.Reconstitute(entity.Device),
            entity.RequiresPasswordChange,
            entity.PasswordChangedAt,
            entity.CodeHash,
            entity.CodeExpiresAt,
            entity.Fails,
            entity.Sends,
            entity.LastSentAt,
            entity.ExpiresAt,
            (ELoginChallengeStatus)entity.Status,
            entity.CompletedAt,
            entity.CreatedAt,
            entity.ModifiedAt);

    public static LoginChallengeEntity ToEntity(LoginChallenge model)
    {
        var entity = new LoginChallengeEntity { Id = model.Id, BusinessId = model.BusinessId };
        Apply(entity, model);
        return entity;
    }

    public static void Apply(LoginChallengeEntity entity, LoginChallenge model)
    {
        entity.BusinessId = model.BusinessId;
        entity.PanelUserId = model.PanelUserId;
        entity.Mobile = model.Mobile.Value;
        entity.Device = model.Device.Value;
        entity.RequiresPasswordChange = model.RequiresPasswordChange;
        entity.PasswordChangedAt = model.PasswordChangedAt;
        entity.CodeHash = model.CodeHash;
        entity.CodeExpiresAt = model.CodeExpiresAt;
        entity.Fails = model.Fails;
        entity.Sends = model.Sends;
        entity.LastSentAt = model.LastSentAt;
        entity.ExpiresAt = model.ExpiresAt;
        entity.Status = (int)model.Status;
        entity.CompletedAt = model.CompletedAt;
        entity.CreatedAt = model.CreatedAt;
        entity.ModifiedAt = model.ModifiedAt;
    }
}
