namespace OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;

/// <summary>
/// نوع رویداد امنیتی (پنتست WSTG-CONF-12 و LOG-01..05).
/// مقدارها همان مقدارهای جدول PanelSecurityEvent در Identity (PR #41) هستند؛ عدد هیچ عضوی را عوض نکنید.
/// </summary>
public enum ESecurityEventType : byte
{
    /// <summary>ورود کامل شد (هر دو مرحله) و نشست باز شد.</summary>
    LoginSuccess = 1,

    /// <summary>نام کاربری یا رمز اشتباه، یا کاربر غیرفعال.</summary>
    LoginFailed = 2,

    /// <summary>کاربر خودش خارج شد.</summary>
    Logout = 3,

    /// <summary>کد پیامکی اشتباه یا منقضی وارد شد.</summary>
    OtpFailed = 4,

    /// <summary>کاربر رمز خود را عوض کرد.</summary>
    PasswordChanged = 5,

    /// <summary>تغییر رمز رد شد (رمز فعلی اشتباه، رمز ضعیف یا تکراری).</summary>
    PasswordChangeFailed = 6,

    /// <summary>ادمین رمز یک کاربر را ریست کرد.</summary>
    PasswordReset = 7,

    /// <summary>یک نام کاربری به آستانه قفل LoginThrottle رسید.</summary>
    UserLocked = 8,

    /// <summary>پاسخ 429 از محدودیت تعداد درخواست بر اساس IP.</summary>
    IpLocked = 9,

    /// <summary>پاسخ 401 یا 403 روی یک API.</summary>
    AccessDenied = 10,

    /// <summary>نشست به دلیل ادمین، تغییر رمز یا تغییر دسترسی بسته شد.</summary>
    SessionRevoked = 11,

    /// <summary>ادمین یک کاربر پنل را فعال یا غیرفعال کرد.</summary>
    UserStatusChanged = 12,

    /// <summary>قدیمی (Maker-Checker حذف شد)؛ فقط برای ردیف‌های قبلی. عدد را دوباره استفاده نکنید.</summary>
    ApprovalSubmitted = 13,

    /// <summary>قدیمی (Maker-Checker حذف شد)؛ فقط برای ردیف‌های قبلی. عدد را دوباره استفاده نکنید.</summary>
    ApprovalDecided = 14,

    /// <summary>
    /// یک کار ادمین (ایجاد، ویرایش، فعال/غیرفعال، تغییر نقش و ...) مستقیم انجام شد یا رد شد؛ دلیل = متد، مسیر، کد
    /// HTTP و ورودی بدون رمز. انجام‌دهنده در ActorUserId است.
    /// </summary>
    AdminAction = 15,

    /// <summary>
    /// کد پیامکی یک کاربر قفل شد (کد اشتباه زیاد در چند challenge) یا سقف پیامک روزانه‌اش پر شد؛ نام کاربر پوشانده ذخیره می‌شود.
    /// </summary>
    OtpLocked = 16,

    /// <summary>درخواستی با نشست معتبر ولی از دستگاه (User-Agent) دیگر؛ نشانهٔ سرقت نشست.</summary>
    /// <remarks>۱۷ و ۱۸ برای step-up-auth رزرو است (StepUpSucceeded=17 و StepUpFailed=18)؛ برای جلوگیری از تداخل در مرج، این‌جا از ۱۹ ادامه می‌دهیم.</remarks>
    DeviceMismatch = 19,

    /// <summary>هشدار خودکار SecurityAlertService: شمارش رویدادها از یک قانون هشدار گذشت.</summary>
    SecurityAlert = 20
}
