namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.SecurityEvents;

public class SecurityEventEntity : IHasBusinessId
{
    public long Id { get; set; }
    public Guid BusinessId { get; set; }
    public byte Type { get; set; }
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
