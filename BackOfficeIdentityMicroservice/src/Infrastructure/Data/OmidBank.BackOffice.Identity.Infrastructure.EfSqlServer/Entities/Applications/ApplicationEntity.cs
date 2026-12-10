namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Applications;

public class ApplicationEntity
{
    public Guid Id { get; set; }
    public string ApplicationName { get; set; } = default!;
    public string Title { get; set; } = default!;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public byte[] RowVersion { get; set; } = default!;
}
