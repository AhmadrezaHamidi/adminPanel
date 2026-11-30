using System.Text.RegularExpressions;

namespace OmidBank.IdentityAdmin.Core.Domain.SecurityEvents;

/// <summary>
/// Append-only security log (pentest LOG-03): the only way in is <see cref="Record"/>; there is no method that
/// changes an event, the repository can only insert, and a database trigger refuses UPDATE and DELETE.
/// LOG-04: passwords, codes and tokens are never written; anything that looks like a JWT or a bearer token is cut.
/// </summary>
public partial class SecurityEvent : AggregateRoot<long>
{
    public const int UserNameMaxLength = 50;
    public const int IpAddressMaxLength = 45;
    public const int UserAgentMaxLength = 256;
    public const int PathMaxLength = 256;
    public const int ReasonMaxLength = 500;

    public ESecurityEventType Type { get; private set; }

    public bool Success { get; private set; }

    /// <summary>The user the event is about (unknown for a wrong user name).</summary>
    public Guid? PanelUserId { get; private set; }

    /// <summary>The name that was typed, also when no such user exists.</summary>
    public string? UserName { get; private set; }

    /// <summary>The admin who did it (reset, deactivate, revoke).</summary>
    public Guid? ActorUserId { get; private set; }

    public string? IpAddress { get; private set; }

    public string? UserAgent { get; private set; }

    public string? Path { get; private set; }

    public string? Reason { get; private set; }

    public DateTime OccurredAt { get; private set; }

    private SecurityEvent()
    {
    }

    public static SecurityEvent Record(
        ESecurityEventType type,
        bool success,
        Guid? panelUserId,
        string? userName,
        string? reason,
        SecurityEventContext context,
        DateTime now)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new SecurityEvent
        {
            Type = type,
            Success = success,
            PanelUserId = panelUserId,
            UserName = Cut(userName, UserNameMaxLength),
            ActorUserId = context.ActorUserId,
            IpAddress = Cut(context.IpAddress, IpAddressMaxLength),
            UserAgent = Cut(Redact(context.UserAgent), UserAgentMaxLength),
            Path = Cut(context.Path, PathMaxLength),
            Reason = Cut(Redact(reason), ReasonMaxLength),
            OccurredAt = now,
            CreatedAt = now,
            ModifiedAt = now
        };
    }

    public static string? Redact(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        var redacted = JwtPattern().Replace(text, "[token]");
        return BearerPattern().Replace(redacted, "Bearer [token]");
    }

    private static string? Cut(string? text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var value = text.Trim();
        return value.Length > maxLength ? value[..maxLength] : value;
    }

    [GeneratedRegex(@"eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]*")]
    private static partial Regex JwtPattern();

    [GeneratedRegex(@"Bearer\s+\S+", RegexOptions.IgnoreCase)]
    private static partial Regex BearerPattern();
}
