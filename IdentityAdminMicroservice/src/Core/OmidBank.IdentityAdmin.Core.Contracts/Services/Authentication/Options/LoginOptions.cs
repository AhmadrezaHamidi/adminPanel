namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Options;

public sealed class LoginOptions
{
    public const string SectionName = "Login";

    /// <summary>Pentest WSTG-SESS-09: concurrent sessions per user; a new login ends the oldest.</summary>
    public int MaxSessions { get; set; } = 1;

    public int SessionLifetimeHours { get; set; } = 24;

    public TimeSpan SessionLifetime => TimeSpan.FromHours(SessionLifetimeHours);
}
