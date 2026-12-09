using OmidBank.BackOffice.Identity.Core.Domain.OtpThrottles;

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

    /// <summary>Wrong SMS codes per user (across challenges) within <see cref="OtpWrongCodesWindowMinutes"/> that lock the user's SMS step. 0 turns it off.</summary>
    public int OtpMaxWrongCodes { get; set; } = 10;

    public int OtpWrongCodesWindowMinutes { get; set; } = 60;

    /// <summary>How long the SMS step stays locked, even with the right password.</summary>
    public int OtpLockMinutes { get; set; } = 30;

    /// <summary>Login SMS per user per (local) day. 0 turns it off.</summary>
    public int OtpMaxSmsPerDay { get; set; } = 10;

    public OtpThrottlePolicy ToOtpPolicy() =>
        new(OtpMaxWrongCodes, TimeSpan.FromMinutes(OtpWrongCodesWindowMinutes), TimeSpan.FromMinutes(OtpLockMinutes), OtpMaxSmsPerDay);

    /// <summary>Password spraying: this many different user names failing from one IP lock the login step for that IP. 0 turns it off.</summary>
    public int SprayMaxUserNames { get; set; } = 10;

    /// <summary>How long a failed user name counts toward <see cref="SprayMaxUserNames"/> (it restarts with every new failure).</summary>
    public int SprayWindowMinutes { get; set; } = 15;

    public TimeSpan SprayWindow => TimeSpan.FromMinutes(SprayWindowMinutes);
}
