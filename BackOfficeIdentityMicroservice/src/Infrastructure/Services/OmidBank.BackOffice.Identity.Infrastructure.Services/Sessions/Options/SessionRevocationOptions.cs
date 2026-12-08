namespace OmidBank.AdminPanel.Infrastructure.Services.Sessions.Options;

/// <summary>بخش «SessionRevocation». کانال باید با AdminPanel:RevocationChannel سرویس‌های دیگر یکی باشد.</summary>
public class SessionRevocationOptions
{
    public const string SectionName = "SessionRevocation";

    public string Channel { get; set; } = "admin-panel:sessions:revoked";
}
