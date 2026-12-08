namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Branches;

public class BranchEntity : IHasBusinessId
{
    public long Id { get; set; }
    public Guid BusinessId { get; set; }
    public string Code { get; set; } = default!;
    public string Title { get; set; } = default!;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public byte[] RowVersion { get; set; } = default!;
}
