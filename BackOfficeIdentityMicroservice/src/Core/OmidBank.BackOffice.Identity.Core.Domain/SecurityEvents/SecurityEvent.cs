using System.Text.RegularExpressions;

namespace OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;

/// <summary>
/// رویداد امنیتی؛ لاگ فقط‌افزودنی (append-only) طبق پنتست LOG-03.
/// <para>
/// قواعد ثابت (invariant):
/// <list type="bullet">
/// <item>تنها راه ساختن رویداد <see cref="Record"/> است و هیچ متدی رویداد ثبت‌شده را تغییر نمی‌دهد.</item>
/// <item>Repository فقط Insert دارد و trigger دیتابیس هر UPDATE و DELETE را رد می‌کند.</item>
/// <item>LOG-04: رمز، کد OTP و توکن هرگز نوشته نمی‌شوند؛ هر چیزی شبیه JWT یا Bearer با <see cref="Redact"/> پاک می‌شود.</item>
/// <item>همه فیلدهای متنی به طول ستون کوتاه می‌شوند تا ثبت لاگ هیچ‌وقت به خاطر طول متن شکست نخورد.</item>
/// </list>
/// </para>
/// </summary>
public partial class SecurityEvent : AggregateRoot<long>
{
    public const int UserNameMaxLength = 50;
    public const int IpAddressMaxLength = 45;
    public const int UserAgentMaxLength = 256;
    public const int PathMaxLength = 256;
    public const int ReasonMaxLength = 500;

    /// <summary>نوع رویداد (ورود، خروج، تغییر رمز، دسترسی غیرمجاز و ...).</summary>
    public ESecurityEventType Type { get; private set; }

    /// <summary>آیا عملیات موفق بود؛ مثلاً ورود موفق در برابر ورود ناموفق.</summary>
    public bool Success { get; private set; }

    /// <summary>کاربری که رویداد درباره اوست؛ برای نام کاربری ناموجود <c>null</c> است.</summary>
    public Guid? PanelUserId { get; private set; }

    /// <summary>
    /// نام کاربری مرتبط. برای کاربر موجود نام ذخیره‌شده او؛ برای نامی که به هیچ کاربری نمی‌خورد فقط شکل ماسک‌شده
    /// (مثل <c>ab***(9)</c>)، چون ممکن است رمزی باشد که در فیلد نام تایپ شده (Domain fix 12، LOG-04).
    /// </summary>
    public string? UserName { get; private set; }

    /// <summary>ادمینی که عملیات را انجام داده (ریست رمز، غیرفعال‌سازی، خروج اجباری)؛ برای رویدادهای خود کاربر <c>null</c>.</summary>
    public Guid? ActorUserId { get; private set; }

    /// <summary>IP درخواست؛ حداکثر <see cref="IpAddressMaxLength"/> کاراکتر (طول IPv6).</summary>
    public string? IpAddress { get; private set; }

    /// <summary>User-Agent درخواست، بعد از حذف توکن‌ها.</summary>
    public string? UserAgent { get; private set; }

    /// <summary>مسیر API که رویداد در آن رخ داده.</summary>
    public string? Path { get; private set; }

    /// <summary>توضیح یا علت (مثلاً «رمز اشتباه»)، بعد از حذف توکن‌ها.</summary>
    public string? Reason { get; private set; }

    /// <summary>زمان رخ دادن رویداد (DateTime.Now سرور).</summary>
    public DateTime OccurredAt { get; private set; }

    private SecurityEvent()
    {
    }

    /// <summary>
    /// ثبت یک رویداد جدید. متن‌ها Trim و به طول ستون کوتاه می‌شوند، متن خالی <c>null</c> ذخیره می‌شود و
    /// User-Agent و Reason از توکن پاک می‌شوند. اطلاعات درخواست و ادمین از <paramref name="context"/> می‌آید.
    /// </summary>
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

    /// <summary>
    /// LOG-04: هر JWT (سه بخش که با <c>eyJ</c> شروع می‌شود) را با <c>[token]</c> و هر <c>Bearer ...</c> را با
    /// <c>Bearer [token]</c> جایگزین می‌کند تا توکن زنده در لاگ نماند.
    /// </summary>
    public static string? Redact(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        var redacted = JwtPattern().Replace(text, "[token]");
        return BearerPattern().Replace(redacted, "Bearer [token]");
    }

    /// <summary>متن خالی را <c>null</c> می‌کند و بقیه را Trim و حداکثر تا <paramref name="maxLength"/> کوتاه می‌کند.</summary>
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
