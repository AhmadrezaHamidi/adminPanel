namespace OmidBank.IdentityAdmin.Core.Domain.LoginChallenges;

/// <summary>
/// The answer of <see cref="LoginChallenge.Verify"/>. A wrong code is an answer, not an exception, because the
/// failure counter must be saved.
/// </summary>
public enum ELoginChallengeVerification
{
    Verified = 1,
    Wrong = 2,
    Locked = 3
}
