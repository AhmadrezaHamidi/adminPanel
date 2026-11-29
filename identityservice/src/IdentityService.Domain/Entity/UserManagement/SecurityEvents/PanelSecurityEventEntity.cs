#nullable enable
using System;
using System.Text.RegularExpressions;

namespace IdentityService.Domain.Entity.UserManagement.SecurityEvents;

/// <summary>
/// پنتست WSTG-CONF-12 / LOG-01..05: یک رویداد امنیتی پنل (ورود، خروج، تغییر رمز، قفل، عدم دسترسی، ابطال نشست).
///
/// فقط-اضافه (LOG-03): setterها private هستند، ریپازیتوری فقط Add دارد، DbContext ویرایش/حذف این جدول را رد می‌کند
/// و trigger دیتابیس (migration AddPanelSecurityEvent) هم UPDATE و DELETE را رد می‌کند.
///
/// LOG-04: رمز، OTP و توکن هیچ‌وقت در Reason نوشته نمی‌شوند؛ Create هم هر چیزی شبیه JWT/Bearer را حذف می‌کند.
/// </summary>
public class PanelSecurityEventEntity
{
    public const int UserNameMaxLength = 50;
    public const int IpMaxLength = 50;
    public const int UserAgentMaxLength = 300;
    public const int PathMaxLength = 200;
    public const int ReasonMaxLength = 300;

    public long Id { get; private set; }

    public PanelSecurityEventType EventType { get; private set; }

    public bool Success { get; private set; }

    /// <summary>کاربری که رویداد دربارهٔ اوست. برای ورود با نام کاربری ناموجود null است.</summary>
    public int? PanelUserId { get; private set; }

    /// <summary>نام کاربری واردشده (حتی اگر وجود نداشته باشد).</summary>
    public string? UserName { get; private set; }

    /// <summary>کاربری که کار را انجام داده، اگر با خود کاربر فرق دارد (مثلاً ادمینی که رمز را ریست کرد).</summary>
    public int? ActorUserId { get; private set; }

    public string? IpAddress { get; private set; }

    public string? UserAgent { get; private set; }

    /// <summary>متد و مسیر API (مثلاً POST /UserManagement/PanelUsers/5/ResetPassword).</summary>
    public string? Path { get; private set; }

    public string? Reason { get; private set; }

    public DateTime CreatedAt { get; private set; }

    // برای EF
    private PanelSecurityEventEntity() { }

    public static PanelSecurityEventEntity Create(
        PanelSecurityEventType eventType,
        bool success,
        int? panelUserId,
        string? userName,
        int? actorUserId,
        string? ipAddress,
        string? userAgent,
        string? path,
        string? reason)
        => new()
        {
            EventType = eventType,
            Success = success,
            PanelUserId = panelUserId,
            UserName = Cut(userName?.Trim(), UserNameMaxLength),
            ActorUserId = actorUserId,
            IpAddress = Cut(ipAddress, IpMaxLength),
            UserAgent = Cut(userAgent, UserAgentMaxLength),
            Path = Cut(path, PathMaxLength),
            Reason = Cut(Redact(reason), ReasonMaxLength),
            CreatedAt = DateTime.Now,
        };

    // LOG-04: اگر اشتباهاً توکن در متن آمد، ذخیره نشود
    private static readonly Regex Secret = new(
        @"(Bearer\s+\S+)|(eyJ[\w-]+\.[\w-]+\.[\w-]*)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static string? Redact(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : Secret.Replace(value, "***");

    private static string? Cut(string? value, int max)
        => string.IsNullOrEmpty(value) ? null : value.Length <= max ? value : value[..max];
}
