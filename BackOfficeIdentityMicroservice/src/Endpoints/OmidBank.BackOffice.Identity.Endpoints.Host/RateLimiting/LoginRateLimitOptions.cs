namespace OmidBank.BackOffice.Identity.Endpoints.Host.RateLimiting;

/// <summary>The "RateLimiting" section: the service's own limit on the login steps, per client IP.</summary>
public class LoginRateLimitOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>
    /// Calls per minute to captcha and the login steps from one IP; 0 turns the limit off. Kong allows 60, so behind
    /// Kong this one only counts when the gateway is bypassed or misconfigured.
    /// </summary>
    public int LoginPerMinute { get; set; } = 100;
}
