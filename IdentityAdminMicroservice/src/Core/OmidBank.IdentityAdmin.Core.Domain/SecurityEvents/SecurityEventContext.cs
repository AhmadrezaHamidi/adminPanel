namespace OmidBank.IdentityAdmin.Core.Domain.SecurityEvents;

/// <summary>Where the event came from: the HTTP request and the signed-in admin, when there is one.</summary>
public sealed record SecurityEventContext(string? IpAddress, string? UserAgent, string? Path, Guid? ActorUserId)
{
    public static readonly SecurityEventContext None = new(null, null, null, null);
}
