using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Response;

public sealed class SecurityEventResponse
{
    public Guid Id { get; set; }

    public ESecurityEventType Type { get; set; }

    public bool Success { get; set; }

    public Guid? PanelUserId { get; set; }

    public string? UserName { get; set; }

    public Guid? ActorUserId { get; set; }

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public string? Path { get; set; }

    public string? Reason { get; set; }

    public DateTime OccurredAt { get; set; }
}
