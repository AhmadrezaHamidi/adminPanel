namespace OmidBank.IdentityAdmin.Core.Domain.LoginChallenges;

public enum ELoginChallengeStatus
{
    Pending = 1,

    /// <summary>The right code was entered and a session was opened. A challenge is used once.</summary>
    Completed = 2,

    /// <summary>Too many wrong codes; the user starts again from the password step (with a captcha).</summary>
    Locked = 3
}
