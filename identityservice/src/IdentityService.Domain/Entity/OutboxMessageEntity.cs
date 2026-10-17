namespace IdentityService.Domain.Entity;

/// <summary>
/// [جدید] Outbox: رویدادهایی که باید بعد از Commit حتماً اجرا یا ارسال شوند
/// (پاک کردن session در Redis، ارسال لاگ امنیتی به Facility).
/// در همان تراکنش تغییر ذخیره می‌شود؛ یک Background Worker آن را پردازش می‌کند.
/// ⚠ اگر IdentityService از قبل Outbox دارد، از همان استفاده کن.
/// </summary>
public partial class OutboxMessageEntity
{
    public long Id { get; private set; }

    public Guid EventId { get; private set; }

    /// <summary>مثلاً «RevokeSessions» یا «SecurityAudit».</summary>
    public string Type { get; private set; } = null!;

    public string Payload { get; private set; } = null!;

    public DateTime OccurredAt { get; private set; }

    public DateTime? ProcessedAt { get; private set; }

    public int Attempts { get; private set; }

    public string? LastError { get; private set; }

    public static OutboxMessageEntity Create(string type, string payload, DateTime now) => new()
    {
        EventId = Guid.NewGuid(),
        Type = type,
        Payload = payload,
        OccurredAt = now,
    };

    public void MarkProcessed(DateTime now) => ProcessedAt = now;

    public void MarkFailed(string error)
    {
        Attempts++;
        LastError = error.Length > 1000 ? error[..1000] : error;
    }
}

public static class OutboxMessageTypes
{
    public const string RevokeSessions = "RevokeSessions";
    public const string SecurityAudit = "SecurityAudit";
}
