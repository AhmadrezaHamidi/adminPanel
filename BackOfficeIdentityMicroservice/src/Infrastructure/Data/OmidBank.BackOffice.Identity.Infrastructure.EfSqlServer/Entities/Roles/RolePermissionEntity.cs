namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Roles;

public class RolePermissionEntity
{
    public long Id { get; set; }
    public long RoleId { get; set; }
    public Guid PermissionId { get; set; }
}
