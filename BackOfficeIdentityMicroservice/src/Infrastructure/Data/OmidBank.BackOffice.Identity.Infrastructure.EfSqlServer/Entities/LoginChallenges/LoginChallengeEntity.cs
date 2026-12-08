namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.LoginChallenges;

public class LoginChallengeEntity : IHasBusinessId
{
    public long Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid PanelUserId { get; set; }
    public string Mobile { get; set; } = default!;
    public string Device { get; set; } = default!;
    public bool RequiresPasswordChange { get; set; }
    public DateTime? PasswordChangedAt { get; set; }
    public string? CodeHash { get; set; }
    public DateTime? CodeExpiresAt { get; set; }
    public int Fails { get; set; }
    public int Sends { get; set; }
    public DateTime? LastSentAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int Status { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public byte[] RowVersion { get; set; } = default!;
}
