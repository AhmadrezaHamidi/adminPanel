namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Roles;

public class RoleEntity : IHasBusinessId
{
    public long Id { get; set; }
    public Guid BusinessId { get; set; }
    public int Kind { get; set; }
    public string PersianTitle { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string? Description { get; set; }
    public int Scope { get; set; }
    public int Status { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public byte[] RowVersion { get; set; } = default!;
    public List<RolePermissionEntity> Permissions { get; set; } = [];
}
