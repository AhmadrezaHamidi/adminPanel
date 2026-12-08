namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.AccessReviews;

public class AccessReviewEntity : IHasBusinessId
{
    public long Id { get; set; }
    public Guid BusinessId { get; set; }
    public string Title { get; set; } = default!;
    public DateTime OpenedAt { get; set; }
    public DateTime Deadline { get; set; }
    public int Status { get; set; }
    public Guid OpenedBy { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public byte[] RowVersion { get; set; } = default!;
    public List<AccessReviewItemEntity> Items { get; set; } = [];
}

public class AccessReviewItemEntity
{
    public long Id { get; set; }
    public long AccessReviewId { get; set; }
    public Guid PanelUserId { get; set; }
    public Guid RoleId { get; set; }
    public int Decision { get; set; }
    public Guid? DecidedBy { get; set; }
    public DateTime? DecidedAt { get; set; }
    public bool AutoRevoked { get; set; }
}
