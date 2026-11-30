using OmidBank.IdentityAdmin.Core.Domain.LoginThrottles.Exceptions;

namespace OmidBank.IdentityAdmin.Core.Domain.LoginThrottles;

/// <summary>
/// Pentest WSTG-AUTH-01: wrong passwords per user name (also for names that do not exist) in a 20 minute window,
/// with a growing delay: up to 5 none, then 10 s, 60 s, 120 s and 300 s.
/// </summary>
public class LoginThrottle : AggregateRoot<long>
{
    public const int UserNameMaxLength = 50;
    public const int LockThreshold = 5;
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

    public static LoginThrottle Reconstitute(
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
        if (now - FirstFailedAt > Window)
            return;

        var wait = DelayAfter(FailedCount) - (now - LastFailedAt);
        if (wait > TimeSpan.Zero)
            throw new LoginThrottledException((int)Math.Ceiling(wait.TotalSeconds));
    }

    /// <summary>One more wrong password. <c>true</c> when this one locked the name (security event UserLocked).</summary>
    public bool RecordFailure(DateTime now)
    {
        if (now - FirstFailedAt > Window)
        {
            FailedCount = 0;
            FirstFailedAt = now;
        }

        FailedCount++;
        LastFailedAt = now;
        ModifiedAt = now;
        return FailedCount == LockThreshold;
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
        < 20 => TimeSpan.FromSeconds(120),
        _ => TimeSpan.FromSeconds(300)
    };
}
