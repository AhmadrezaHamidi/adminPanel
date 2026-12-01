namespace OmidBank.AdminPanel.Infrastructure.EfSqlServer.Entities.Approvals;

public class ApprovalRequestEntity : IHasBusinessId
{
    public long Id { get; set; }
    public Guid BusinessId { get; set; }
    public string Operation { get; set; } = default!;
    public Guid? TargetId { get; set; }
    public string? Payload { get; set; }
    public Guid RequestedBy { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int Status { get; set; }
    public Guid? DecidedBy { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? DecisionReason { get; set; }
    public DateTime? AppliedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public byte[] RowVersion { get; set; } = default!;
}
