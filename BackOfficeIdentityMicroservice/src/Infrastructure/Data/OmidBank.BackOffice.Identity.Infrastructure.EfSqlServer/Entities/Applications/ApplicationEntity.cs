namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Applications;

public class ApplicationEntity : IHasBusinessId
{
    public long Id { get; set; }
    public Guid BusinessId { get; set; }
    public string ApplicationName { get; set; } = default!;
    public string Title { get; set; } = default!;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public byte[] RowVersion { get; set; } = default!;
}
