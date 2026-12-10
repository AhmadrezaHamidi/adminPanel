namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Permissions;

public class PermissionEntity
{
    public Guid Id { get; set; }
    public string? Key { get; set; }
    public string Title { get; set; } = default!;
    public string? EnTitle { get; set; }
    public string? Url { get; set; }
    public string? IconName { get; set; }
    public Guid? ParentId { get; set; }
    public string? Description { get; set; }
    public bool IsInternal { get; set; }
    public int Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public byte[] RowVersion { get; set; } = default!;
}
