namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.LoginThrottles;

public class LoginThrottleEntity
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = default!;
    public int FailedCount { get; set; }
    public DateTime FirstFailedAt { get; set; }
    public DateTime LastFailedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public byte[] RowVersion { get; set; } = default!;
}
