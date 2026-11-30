using System.Security.Cryptography;
using System.Text;
using OmidBank.AdminPanel.Core.Domain.Common;
using OmidBank.AdminPanel.Core.Domain.LoginChallenges.Exceptions;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;
using OmidBank.AdminPanel.Core.Domain.PanelUsers.Exceptions;

namespace OmidBank.AdminPanel.Core.Domain.LoginChallenges;

/// <summary>
/// Pentest WSTG-AUTH-06, the second login step. The password step opens a challenge (its <c>BusinessId</c> is the
/// <c>otpTracker</c> the client gets); the SMS code completes it. Bound to the device of the password step.
/// A user who must change the password changes it on the challenge first, and only then gets a code.
/// </summary>
public class LoginChallenge : AggregateRoot<long>
{
    /// <summary>
    /// Domain fix 4: wrong codes for the whole challenge, not per code. A resend does not give new guesses, so 5 sends
    /// cannot turn into 25 guesses.
    /// </summary>
    public const int MaxFails = 5;
    public const int MaxSends = 5;
    public static readonly TimeSpan ResendInterval = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(3);
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    public Guid PanelUserId { get; private set; }

    public Msisdn Mobile { get; private set; } = default!;

    public DeviceFingerprint Device { get; private set; } = default!;

    public bool RequiresPasswordChange { get; private set; }

    public DateTime? PasswordChangedAt { get; private set; }

    public string? CodeHash { get; private set; }

    public DateTime? CodeExpiresAt { get; private set; }

    public int Fails { get; private set; }

    public int Sends { get; private set; }

    public DateTime? LastSentAt { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    public ELoginChallengeStatus Status { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    /// <summary>A code can go out once the password is in order.</summary>
    public bool CanSendCode => !RequiresPasswordChange || PasswordChangedAt is not null;

    private LoginChallenge()
    {
    }

    /// <summary>The password was right: open the second step for this user on this device.</summary>
    public static LoginChallenge Open(PanelUser user, DeviceFingerprint device, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(device);
        user.EnsureCanLogIn();

        return new LoginChallenge
        {
            PanelUserId = user.BusinessId,
            Mobile = user.Mobile,
            Device = device,
            RequiresPasswordChange = user.MustChangePassword,
            ExpiresAt = now.Add(Lifetime),
            Status = ELoginChallengeStatus.Pending,
            CreatedAt = now,
            ModifiedAt = now
        };
    }

    internal static LoginChallenge Reconstitute(
        long id,
        Guid businessId,
        Guid panelUserId,
        Msisdn mobile,
        DeviceFingerprint device,
        bool requiresPasswordChange,
        DateTime? passwordChangedAt,
        string? codeHash,
        DateTime? codeExpiresAt,
        int fails,
        int sends,
        DateTime? lastSentAt,
        DateTime expiresAt,
        ELoginChallengeStatus status,
        DateTime? completedAt,
        DateTime createdAt,
        DateTime modifiedAt) =>
        new()
        {
            Id = id,
            BusinessId = BusinessIds.Require(businessId),
            PanelUserId = panelUserId,
            Mobile = mobile,
            Device = device,
            RequiresPasswordChange = requiresPasswordChange,
            PasswordChangedAt = passwordChangedAt,
            CodeHash = codeHash,
            CodeExpiresAt = codeExpiresAt,
            Fails = fails,
            Sends = sends,
            LastSentAt = lastSentAt,
            ExpiresAt = expiresAt,
            Status = status,
            CompletedAt = completedAt,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };

    /// <summary>Pending, not expired and from the same device; anything else reads as "start again".</summary>
    public void EnsureOpenFrom(DeviceFingerprint device, DateTime now)
    {
        if (Status != ELoginChallengeStatus.Pending || now >= ExpiresAt || device != Device)
            throw new LoginChallengeExpiredException();
    }

    /// <summary>The user changed the temporary password on this challenge; a code can be sent now.</summary>
    public void MarkPasswordChanged(DeviceFingerprint device, DateTime now)
    {
        EnsureOpenFrom(device, now);
        if (!RequiresPasswordChange)
            throw new PasswordChangeNotRequiredException();

        PasswordChangedAt = now;
        ModifiedAt = now;
    }

    /// <summary>First send and every resend: at least 60 seconds apart, at most 5 per challenge.</summary>
    public void SendCode(OtpCode code, DeviceFingerprint device, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(code);
        EnsureOpenFrom(device, now);
        if (!CanSendCode)
            throw new LoginPasswordChangeRequiredException();
        if (Sends >= MaxSends)
            throw new OtpSendLimitException();
        if (LastSentAt is { } last && now - last < ResendInterval)
            throw new OtpResendTooSoonException((int)Math.Ceiling((ResendInterval - (now - last)).TotalSeconds));

        CodeHash = HashOf(code.Value);
        CodeExpiresAt = now.Add(CodeLifetime);
        Sends++;
        LastSentAt = now;
        ModifiedAt = now;
    }

    /// <summary>
    /// Right code in time: completed (one use). Wrong or late: one more failure; the fifth locks the challenge.
    /// The code is checked in constant time.
    /// </summary>
    public ELoginChallengeVerification Verify(string? code, DeviceFingerprint device, DateTime now)
    {
        EnsureOpenFrom(device, now);
        if (CodeHash is null)
            throw new OtpNotSentException();

        var right = OtpCode.TryOf(code, out var otp)
                    && CodeExpiresAt is { } expires && now < expires
                    && CryptographicOperations.FixedTimeEquals(
                        Encoding.ASCII.GetBytes(HashOf(otp!.Value)),
                        Encoding.ASCII.GetBytes(CodeHash));

        ModifiedAt = now;
        if (right)
        {
            Status = ELoginChallengeStatus.Completed;
            CompletedAt = now;
            CodeHash = null;
            return ELoginChallengeVerification.Verified;
        }

        Fails++;
        if (Fails < MaxFails)
            return ELoginChallengeVerification.Wrong;

        Status = ELoginChallengeStatus.Locked;
        CodeHash = null;
        return ELoginChallengeVerification.Locked;
    }

    /// <summary>Salted with the challenge id, so the same code on two challenges has two hashes.</summary>
    private string HashOf(string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{BusinessId:N}:{code}")));
}
