namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelSessions;

public class PanelSessionEntity : IHasBusinessId
{
    public long Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid PanelUserId { get; set; }
    public string TokenHash { get; set; } = default!;
    public string Device { get; set; } = default!;
    public string? IpAddress { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public DateTime? StepUpUntil { get; set; }
    public int Status { get; set; }
    public DateTime? EndedAt { get; set; }
    public int? EndReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public byte[] RowVersion { get; set; } = default!;
}
