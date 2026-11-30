namespace OmidBank.IdentityAdmin.Core.Domain.PanelSessions;

public enum ESessionEndReason
{
    LoggedOut = 1,

    /// <summary>Pentest WSTG-SESS-09: a newer login pushed this one out.</summary>
    ConcurrentLimit = 2,

    PasswordChanged = 3,

    /// <summary>An admin reset the password.</summary>
    PasswordReset = 4,

    UserDeactivated = 5,

    /// <summary>The user's roles or a role's permissions changed (formerly LogoutAffectedPanelUsers).</summary>
    AccessChanged = 6,

    /// <summary>«خروج اجباری» by an admin.</summary>
    RevokedByAdmin = 7
}
