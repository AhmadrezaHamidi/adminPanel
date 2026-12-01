namespace OmidBank.AdminPanel.Core.Domain.SecurityEvents;

/// <summary>Pentest WSTG-CONF-12 / LOG-01..05. Same values as the PanelSecurityEvent table of Identity (PR #41).</summary>
public enum ESecurityEventType : byte
{
    LoginSuccess = 1,
    LoginFailed = 2,
    Logout = 3,
    OtpFailed = 4,
    PasswordChanged = 5,
    PasswordChangeFailed = 6,

    /// <summary>An admin reset a user's password.</summary>
    PasswordReset = 7,

    /// <summary>A user name reached the lock threshold of the login throttle.</summary>
    UserLocked = 8,

    /// <summary>429 from the IP rate limit.</summary>
    IpLocked = 9,

    /// <summary>401 or 403 on an API.</summary>
    AccessDenied = 10,

    /// <summary>A session was ended by an admin, a password change or an access change.</summary>
    SessionRevoked = 11,

    /// <summary>An admin activated or deactivated a panel user.</summary>
    UserStatusChanged = 12,

    /// <summary>A sensitive operation was submitted for a second admin's approval (maker-checker).</summary>
    ApprovalSubmitted = 13,

    /// <summary>An approval was approved and applied (success) or rejected / cancelled (failure); the reason holds the operation.</summary>
    ApprovalDecided = 14
}
