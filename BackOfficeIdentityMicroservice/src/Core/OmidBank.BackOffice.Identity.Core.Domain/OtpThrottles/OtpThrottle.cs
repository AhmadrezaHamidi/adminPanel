using OmidBank.BackOffice.Identity.Core.Domain.OtpThrottles.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.OtpThrottles;

/// <summary>
/// سقف کد پیامکی برای هر کاربر، نه هر challenge (بازبینی امنیتی ورود، مورد ۲). <c>LoginChallenge.MaxFails</c> فقط
/// همان challenge را می‌بندد و با رمز درست می‌شد challenge تازه گرفت؛ این شمارنده روی خود کاربر می‌ماند:
/// <list type="bullet">
/// <item><see cref="OtpThrottlePolicy.MaxWrongCodes"/> کد اشتباه در <see cref="OtpThrottlePolicy.WrongCodesWindow"/>
/// (در همه challengeهای کاربر) کد پیامکی کاربر را <see cref="OtpThrottlePolicy.LockDuration"/> قفل می‌کند، حتی اگر رمز را درست بزند.</item>
/// <item>حداکثر <see cref="OtpThrottlePolicy.MaxSmsPerDay"/> پیامک کد ورود در هر روز (تاریخ محلی).</item>
/// <item>فقط ورود کامل (کد درست) شمارنده‌ها را صفر می‌کند (<see cref="Reset"/>)؛ رمز درست صفر نمی‌کند.</item>
/// </list>
/// </summary>
public class OtpThrottle : AggregateRoot<Guid>
{
    /// <summary>کاربری که این شمارنده مال اوست (یکتا).</summary>
    public Guid PanelUserId { get; private set; }

    /// <summary>کد اشتباه در پنجره فعلی.</summary>
    public int WrongCodes { get; private set; }

    /// <summary>اولین کد اشتباه پنجره فعلی؛ بدون اشتباه <c>null</c>.</summary>
    public DateTime? WindowStartedAt { get; private set; }

    /// <summary>تا این لحظه کد پیامکی کاربر قفل است؛ بدون قفل <c>null</c>.</summary>
    public DateTime? LockedUntil { get; private set; }

    /// <summary>روزی (تاریخ محلی) که <see cref="SmsSent"/> برای آن شمرده شده.</summary>
    public DateTime SmsDay { get; private set; }

    /// <summary>پیامک‌های کد ورود در <see cref="SmsDay"/>.</summary>
    public int SmsSent { get; private set; }

    private OtpThrottle()
    {
    }

    /// <summary>شمارنده تازه با صفر اشتباه و صفر پیامک برای یک کاربر.</summary>
    public static OtpThrottle Start(Guid panelUserId, DateTime now) =>
        new()
        {
            PanelUserId = BusinessIds.Require(panelUserId),
            SmsDay = now.Date,
            CreatedAt = now,
            ModifiedAt = now
        };

    /// <summary>بازسازی از دیتابیس بدون اعتبارسنجی دوباره (فقط لایه EF و تست‌ها).</summary>
    internal static OtpThrottle Reconstitute(
        Guid id,
        Guid panelUserId,
        int wrongCodes,
        DateTime? windowStartedAt,
        DateTime? lockedUntil,
        DateTime smsDay,
        int smsSent,
        DateTime createdAt,
        DateTime modifiedAt) =>
        new()
        {
            Id = BusinessIds.Require(id),
            PanelUserId = panelUserId,
            WrongCodes = wrongCodes,
            WindowStartedAt = windowStartedAt,
            LockedUntil = lockedUntil,
            SmsDay = smsDay,
            SmsSent = smsSent,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };

    public bool IsLocked(DateTime now) => LockedUntil is { } until && now < until;

    /// <summary>پیش از بررسی کد و پیش از هر ارسال؛ اگر قفل است <see cref="OtpUserLockedException"/> با دقیقه‌های باقی‌مانده.</summary>
    public void EnsureNotLocked(DateTime now)
    {
        if (IsLocked(now))
            throw new OtpUserLockedException((int)Math.Ceiling((LockedUntil!.Value - now).TotalMinutes));
    }

    /// <summary>
    /// یک کد اشتباه دیگر (در هر challenge). پنجره از اولین اشتباه حساب می‌شود و بعد از تمام شدنش از نو شروع می‌شود.
    /// <c>true</c> یعنی همین اشتباه کاربر را قفل کرد (برای ثبت رویداد امنیتی)؛ شمارنده برای بعد از قفل صفر می‌شود.
    /// </summary>
    public bool RecordWrongCode(OtpThrottlePolicy policy, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ModifiedAt = now;
        if (policy.MaxWrongCodes <= 0 || IsLocked(now))
            return false;

        if (WindowStartedAt is not { } start || now - start >= policy.WrongCodesWindow)
        {
            WrongCodes = 0;
            WindowStartedAt = now;
        }

        WrongCodes++;
        if (WrongCodes < policy.MaxWrongCodes)
            return false;

        LockedUntil = now.Add(policy.LockDuration);
        WrongCodes = 0;
        WindowStartedAt = null;
        return true;
    }

    /// <summary>
    /// پیش از ارسال پیامک: قفل نباشد (<see cref="OtpUserLockedException"/>) و سقف روزانه پر نشده باشد
    /// (<see cref="OtpDailySmsLimitException"/>). ارسال را می‌شمارد؛ <c>true</c> یعنی همین ارسال آخرین ارسال مجاز امروز بود.
    /// </summary>
    public bool RecordSms(OtpThrottlePolicy policy, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(policy);
        EnsureNotLocked(now);
        if (SmsDay != now.Date)
        {
            SmsDay = now.Date;
            SmsSent = 0;
        }

        if (policy.MaxSmsPerDay > 0 && SmsSent >= policy.MaxSmsPerDay)
            throw new OtpDailySmsLimitException();

        SmsSent++;
        ModifiedAt = now;
        return policy.MaxSmsPerDay > 0 && SmsSent == policy.MaxSmsPerDay;
    }

    /// <summary>ورود کامل شد (کد درست): کد اشتباه، قفل و پیامک‌های امروز صفر می‌شوند.</summary>
    public void Reset(DateTime now)
    {
        WrongCodes = 0;
        WindowStartedAt = null;
        LockedUntil = null;
        SmsDay = now.Date;
        SmsSent = 0;
        ModifiedAt = now;
    }

    /// <summary>
    /// ثانیه تا وقتی که دوباره می‌شود کد گرفت یا وارد کرد (برای Retry-After): پایان قفل، یا اگر سقف روزانه پر است
    /// نیمه‌شب بعد. <c>null</c> یعنی منعی نیست.
    /// </summary>
    public int? RetryAfterSeconds(OtpThrottlePolicy policy, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(policy);
        if (IsLocked(now))
            return (int)Math.Ceiling((LockedUntil!.Value - now).TotalSeconds);
        if (policy.MaxSmsPerDay > 0 && SmsDay == now.Date && SmsSent >= policy.MaxSmsPerDay)
            return (int)Math.Ceiling((now.Date.AddDays(1) - now).TotalSeconds);
        return null;
    }
}
