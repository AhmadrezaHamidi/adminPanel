namespace IdentityService.Domain.Entity.UserManagement.SecurityEvents;

/// <summary>
/// پنتست WSTG-CONF-12 / LOG-01..05: نوع رویداد امنیتی پنل ادمین.
/// عددها در دیتابیس ذخیره می‌شوند؛ عدد قبلی را عوض نکنید، فقط به آخر اضافه کنید.
/// </summary>
public enum PanelSecurityEventType : byte
{
    LoginSuccess = 1,
    LoginFailed = 2,
    Logout = 3,
    OtpFailed = 4,
    PasswordChanged = 5,
    PasswordChangeFailed = 6,
    /// <summary>بازنشانی رمز کاربر توسط ادمین.</summary>
    PasswordReset = 7,
    /// <summary>قفل شدن نام کاربری بعد از تلاش ناموفق زیاد (تأخیر پلکانی LoginHandler).</summary>
    UserLocked = 8,
    /// <summary>429 از IpRateLimiting.</summary>
    IpLocked = 9,
    /// <summary>401 یا 403 روی یک API.</summary>
    AccessDenied = 10,
    /// <summary>خروج اجباری / باطل شدن نشست توسط ادمین یا تغییر دسترسی.</summary>
    SessionRevoked = 11,
    /// <summary>فعال/غیرفعال شدن کاربر پنل توسط ادمین.</summary>
    UserStatusChanged = 12,
}
