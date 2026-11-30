using OmidBank.AdminPanel.Core.Domain.LoginThrottles.Exceptions;

namespace OmidBank.AdminPanel.Core.Domain.LoginThrottles;

/// <summary>
/// Pentest WSTG-AUTH-01: wrong passwords per user name (also for names that do not exist), with a growing delay:
/// up to 5 none, then 10 s, 60 s and 120 s, and from 20 on a 30 minute lock after every wrong password.
/// Domain fix 8: the window slides. The count clears only after <see cref="Window"/> with no wrong password, counted
/// from the end of the current wait, so slow guessing (one try every few minutes) no longer starts from zero.
/// </summary>
public class LoginThrottle : AggregateRoot<long>
{
    public const int UserNameMaxLength = 50;
    /// <summary>The count at which the delays start; reaching it is logged as security event UserLocked.</summary>
    public const int LockThreshold = 5;

    /// <summary>From this count on, every wrong password locks the name for <see cref="LongLock"/>; logged again as UserLocked.</summary>
    public const int LongLockThreshold = 20;

    public static readonly TimeSpan LongLock = TimeSpan.FromMinutes(30);

    /// <summary>Quiet time, after the current wait ends, that clears the count.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(20);

    /// <summary>Lower-case, trimmed: the key.</summary>
    public string UserName { get; private set; } = default!;

    public int FailedCount { get; private set; }

    public DateTime FirstFailedAt { get; private set; }

    public DateTime LastFailedAt { get; private set; }

    private LoginThrottle()
    {
    }

    public static LoginThrottle Start(string userName, DateTime now)
    {
        var key = Normalize(userName);
        return new LoginThrottle
        {
            UserName = key,
            FailedCount = 0,
            FirstFailedAt = now,
            LastFailedAt = now,
            CreatedAt = now,
            ModifiedAt = now
        };
    }

    internal static LoginThrottle Reconstitute(
        long id,
        Guid businessId,
        string userName,
        int failedCount,
        DateTime firstFailedAt,
        DateTime lastFailedAt,
        DateTime createdAt,
        DateTime modifiedAt) =>
        new()
        {
            Id = id,
            BusinessId = BusinessIds.Require(businessId),
            UserName = userName,
            FailedCount = failedCount,
            FirstFailedAt = firstFailedAt,
            LastFailedAt = lastFailedAt,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };

    public static string Normalize(string? userName)
    {
        var key = (userName ?? string.Empty).Trim().ToLowerInvariant();
        return key.Length > UserNameMaxLength ? key[..UserNameMaxLength] : key;
    }

    /// <summary>Before the password is checked.</summary>
    public void EnsureAllowed(DateTime now)
    {
        if (IsExpired(now))
            return;

        var wait = DelayAfter(FailedCount) - (now - LastFailedAt);
        if (wait > TimeSpan.Zero)
            throw new LoginThrottledException((int)Math.Ceiling(wait.TotalSeconds));
    }

    /// <summary>
    /// One more wrong password. <c>true</c> when this one reached <see cref="LockThreshold"/> or
    /// <see cref="LongLockThreshold"/> (security event UserLocked).
    /// </summary>
    public bool RecordFailure(DateTime now)
    {
        if (IsExpired(now))
        {
            FailedCount = 0;
            FirstFailedAt = now;
        }

        FailedCount++;
        LastFailedAt = now;
        ModifiedAt = now;
        return FailedCount is LockThreshold or LongLockThreshold;
    }

    /// <summary>The right password clears the counter.</summary>
    public void Reset(DateTime now)
    {
        FailedCount = 0;
        FirstFailedAt = now;
        LastFailedAt = now;
        ModifiedAt = now;
    }

    public static TimeSpan DelayAfter(int failed) => failed switch
    {
        < 5 => TimeSpan.Zero,
        < 10 => TimeSpan.FromSeconds(10),
        < 15 => TimeSpan.FromSeconds(60),
        < LongLockThreshold => TimeSpan.FromSeconds(120),
        _ => LongLock
    };

    /// <summary>The count is stale: <see cref="Window"/> passed with no wrong password after the current wait ended.</summary>
    private bool IsExpired(DateTime now) => now - LastFailedAt >= DelayAfter(FailedCount) + Window;
}
