using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelSessions.MappingProfile;

public static class PanelSessionEntityProfile
{
    public static PanelSession ToDomain(PanelSessionEntity entity) =>
        PanelSession.Reconstitute(
            entity.BusinessId,
            entity.PanelUserId,
            TokenHash.Reconstitute(entity.TokenHash),
            DeviceFingerprint.Reconstitute(entity.Device),
            entity.IpAddress,
            entity.StartedAt,
            entity.ExpiresAt,
            entity.LastSeenAt,
            entity.StepUpUntil,
            (EPanelSessionStatus)entity.Status,
            entity.EndedAt,
            entity.EndReason is { } reason ? (ESessionEndReason)reason : null,
            entity.CreatedAt,
            entity.ModifiedAt);

    public static PanelSessionEntity ToEntity(PanelSession model)
    {
        var entity = new PanelSessionEntity { BusinessId = model.Id };
        Apply(entity, model);
        return entity;
    }

    public static void Apply(PanelSessionEntity entity, PanelSession model)
    {
        entity.BusinessId = model.Id;
        entity.PanelUserId = model.PanelUserId;
        entity.TokenHash = model.TokenHash.Value;
        entity.Device = model.Device.Value;
        entity.IpAddress = model.IpAddress;
        entity.StartedAt = model.StartedAt;
        entity.ExpiresAt = model.ExpiresAt;
        entity.LastSeenAt = model.LastSeenAt;
        entity.StepUpUntil = model.StepUpUntil;
        entity.Status = (int)model.Status;
        entity.EndedAt = model.EndedAt;
        entity.EndReason = model.EndReason is { } reason ? (int)reason : null;
        entity.CreatedAt = model.CreatedAt;
        entity.ModifiedAt = model.ModifiedAt;
    }
}
