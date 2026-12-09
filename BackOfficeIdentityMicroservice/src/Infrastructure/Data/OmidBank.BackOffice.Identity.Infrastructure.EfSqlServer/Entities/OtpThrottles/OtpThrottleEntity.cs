namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.OtpThrottles;

public class OtpThrottleEntity : IHasBusinessId
{
    public long Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid PanelUserId { get; set; }
    public int WrongCodes { get; set; }
    public DateTime? WindowStartedAt { get; set; }
    public DateTime? LockedUntil { get; set; }
    public DateTime SmsDay { get; set; }
    public int SmsSent { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public byte[] RowVersion { get; set; } = default!;
}
