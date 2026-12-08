namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelUsers;

/// <summary>A previous password hash of a user; <see cref="Position"/> 0 is the most recent.</summary>
public class PanelUserPasswordHistoryEntity
{
    public long Id { get; set; }
    public long PanelUserId { get; set; }
    public int Position { get; set; }
    public string PasswordHash { get; set; } = default!;
}
