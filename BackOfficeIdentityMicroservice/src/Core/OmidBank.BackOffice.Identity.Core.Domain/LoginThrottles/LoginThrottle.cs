using System.Security.Cryptography;
using System.Text;
using OmidBank.BackOffice.Identity.Core.Domain.LoginThrottles.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.LoginThrottles;

/// <summary>
/// شمارنده رمز اشتباه برای هر نام کاربری، حتی نام‌هایی که وجود ندارند (پنتست WSTG-AUTH-01)، با تأخیر رو به افزایش
/// (<see cref="DelayAfter"/>): تا ۴ اشتباه بدون تأخیر، از ۵ تا ۹ ده ثانیه، از ۱۰ تا ۱۴ شصت ثانیه، از ۱۵ تا ۱۹
/// ۱۲۰ ثانیه، و از ۲۰ به بعد بعد از هر رمز اشتباه <see cref="LongLock"/> (۳۰ دقیقه) قفل.
/// <para>
/// Domain fix 8، پنجره لغزان: شمارنده فقط وقتی صفر می‌شود که پس از پایان انتظار فعلی، به اندازه <see cref="Window"/>
/// هیچ رمز اشتباهی نیاید. پس حدس آهسته (هر چند دقیقه یک بار) دیگر از صفر شروع نمی‌شود.
/// </para>
/// <para>کلید ردیف هش نام کاربری است، نه خود متن تایپ‌شده (<see cref="Normalize"/>).</para>
/// </summary>
public class LoginThrottle : AggregateRoot<long>
{
    /// <summary>طول ستون کلید؛ هش Base64 (۴۴ کاراکتر) در آن جا می‌شود.</summary>
    public const int UserNameMaxLength = 50;

    /// <summary>تعدادی که تأخیرها از آن شروع می‌شوند؛ رسیدن به آن رویداد امنیتی UserLocked ثبت می‌کند.</summary>
    public const int LockThreshold = 5;

    /// <summary>از این تعداد به بعد هر رمز اشتباه نام را <see cref="LongLock"/> قفل می‌کند؛ رسیدن به آن دوباره UserLocked ثبت می‌شود.</summary>
    public const int LongLockThreshold = 20;

    /// <summary>مدت قفل طولانی بعد از <see cref="LongLockThreshold"/> اشتباه.</summary>
    public static readonly TimeSpan LongLock = TimeSpan.FromMinutes(30);

    /// <summary>مدت سکوتی (بعد از پایان انتظار فعلی) که شمارنده را صفر می‌کند.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(20);

    /// <summary>کلید حاصل از <see cref="Normalize"/>: هش است، هرگز متن تایپ‌شده (نام ستون همان نام قدیمی مانده).</summary>
    public string UserName { get; private set; } = default!;

    /// <summary>تعداد رمز اشتباه در پنجره فعلی.</summary>
    public int FailedCount { get; private set; }

    /// <summary>اولین اشتباه پنجره فعلی (فقط برای گزارش؛ انقضا از <see cref="LastFailedAt"/> حساب می‌شود).</summary>
    public DateTime FirstFailedAt { get; private set; }

    /// <summary>آخرین رمز اشتباه؛ انتظار و انقضا از این لحظه حساب می‌شوند.</summary>
    public DateTime LastFailedAt { get; private set; }

    private LoginThrottle()
    {
    }

    /// <summary>شمارنده تازه با صفر اشتباه برای یک کلید (هش نام، نه متن تایپ‌شده).</summary>
    /// <param name="key">مقداری که <see cref="Normalize"/> برگردانده؛ Repository ردیف را با همین کلید پیدا می‌کند. کلید خالی خطا می‌دهد.</param>
    public static LoginThrottle Start(string key, DateTime now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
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

    /// <summary>بازسازی از دیتابیس بدون اعتبارسنجی دوباره. Domain fix 10: <c>internal</c> است تا فقط لایه EF و تست‌ها (InternalsVisibleTo) آن را صدا بزنند و لایه Application نتواند قواعد ساخت را دور بزند.</summary>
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

    /// <summary>
    /// Domain fix 12 (پنتست LOG-04): کلید، SHA-256 به شکل Base64 از نام Trim‌شده و با حروف کوچک است (۴۴ کاراکتر که در
    /// ستون ۵۰ کاراکتری جا می‌شود، پس migration لازم نیست). گاهی رمز اشتباهی در فیلد نام کاربری تایپ می‌شود و متن
    /// تایپ‌شده نباید ذخیره شود. یک نام با هر حالت حروف، یک کلید دارد.
    /// </summary>
    public static string Normalize(string? userName)
    {
        var name = (userName ?? string.Empty).Trim().ToLowerInvariant();
        return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(name)));
    }

    /// <summary>پیش از بررسی رمز صدا زده می‌شود؛ اگر انتظار تمام نشده <see cref="LoginThrottledException"/> با ثانیه‌های باقی‌مانده می‌دهد.</summary>
    public void EnsureAllowed(DateTime now)
    {
        if (IsExpired(now))
            return;

        var wait = DelayAfter(FailedCount) - (now - LastFailedAt);
        if (wait > TimeSpan.Zero)
            throw new LoginThrottledException((int)Math.Ceiling(wait.TotalSeconds));
    }

    /// <summary>
    /// یک رمز اشتباه دیگر؛ اگر شمارنده منقضی شده بود از نو شروع می‌شود. <c>true</c> یعنی همین اشتباه به
    /// <see cref="LockThreshold"/> یا <see cref="LongLockThreshold"/> رسید و باید رویداد UserLocked ثبت شود.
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

    /// <summary>رمز درست شمارنده را صفر می‌کند.</summary>
    public void Reset(DateTime now)
    {
        FailedCount = 0;
        FirstFailedAt = now;
        LastFailedAt = now;
        ModifiedAt = now;
    }

    /// <summary>انتظار لازم بعد از <paramref name="failed"/> رمز اشتباه (جدول بالای کلاس).</summary>
    public static TimeSpan DelayAfter(int failed) => failed switch
    {
        < 5 => TimeSpan.Zero,
        < 10 => TimeSpan.FromSeconds(10),
        < 15 => TimeSpan.FromSeconds(60),
        < LongLockThreshold => TimeSpan.FromSeconds(120),
        _ => LongLock
    };

    /// <summary>شمارنده کهنه است: بعد از پایان انتظار فعلی، <see cref="Window"/> بدون رمز اشتباه گذشته.</summary>
    private bool IsExpired(DateTime now) => now - LastFailedAt >= DelayAfter(FailedCount) + Window;
}
