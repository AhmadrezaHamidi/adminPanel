using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.SecurityEvents.MappingProfile;

/// <summary>One way only: an event is written once and read back as a response, never as a domain object to change.</summary>
public static class SecurityEventEntityProfile
{
    public static SecurityEventEntity ToEntity(SecurityEvent model) => new()
    {
        BusinessId = model.BusinessId,
        Type = (byte)model.Type,
        Success = model.Success,
        PanelUserId = model.PanelUserId,
        UserName = model.UserName,
        ActorUserId = model.ActorUserId,
        IpAddress = model.IpAddress,
        UserAgent = model.UserAgent,
        Path = model.Path,
        Reason = model.Reason,
        OccurredAt = model.OccurredAt
    };
}
