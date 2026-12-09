namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;

public sealed class LoginOptions
{
    public const string SectionName = "Login";

    /// <summary>Pentest WSTG-SESS-09: concurrent sessions per user; a new login ends the oldest.</summary>
    public int MaxSessions { get; set; } = 1;

    /// <summary>
    /// Absolute session lifetime (PanelSession.ExpiresAt), counted from login, idle or not. The session cookies have no
    /// Expires/Max-Age (closing the browser drops them); this is the server-side end.
    /// </summary>
    public int SessionLifetimeHours { get; set; } = 2;

    public TimeSpan SessionLifetime => TimeSpan.FromHours(SessionLifetimeHours);

    /// <summary>Idle timeout: a session with no request for this many minutes ends. 0 turns it off.</summary>
    public int IdleTimeoutMinutes { get; set; } = 15;

    /// <summary>Minutes a step-up (password re-entry) stays valid for sensitive admin actions. 0 turns step-up off.</summary>
    public int StepUpMinutes { get; set; } = 5;

    public TimeSpan StepUpValidity => TimeSpan.FromMinutes(StepUpMinutes);

    public TimeSpan IdleTimeout => TimeSpan.FromMinutes(IdleTimeoutMinutes);
}
