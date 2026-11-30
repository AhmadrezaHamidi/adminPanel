namespace OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Entities.PanelUsers;

public class PanelUserRoleEntity
{
    public long Id { get; set; }
    public long PanelUserId { get; set; }
    public Guid RoleId { get; set; }
    public int RoleKind { get; set; }
}
