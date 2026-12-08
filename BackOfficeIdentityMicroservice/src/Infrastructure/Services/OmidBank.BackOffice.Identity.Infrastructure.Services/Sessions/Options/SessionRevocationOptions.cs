namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Sessions.Options;

/// <summary>بخش «SessionRevocation». کانال باید با BackOfficeIdentity:RevocationChannel سرویس‌های دیگر یکی باشد.</summary>
public class SessionRevocationOptions
{
    public const string SectionName = "SessionRevocation";

    public string Channel { get; set; } = "admin-panel:sessions:revoked";
}
