namespace OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;

/// <summary>علت بسته شدن نشست؛ اولین علت حفظ می‌شود.</summary>
public enum ESessionEndReason
{
    /// <summary>کاربر خودش خارج شد.</summary>
    LoggedOut = 1,

    /// <summary>پنتست WSTG-SESS-09: ورود جدیدتر این نشست را بیرون کرد (سقف نشست هم‌زمان).</summary>
    ConcurrentLimit = 2,

    /// <summary>کاربر رمز خود را عوض کرد.</summary>
    PasswordChanged = 3,

    /// <summary>ادمین رمز را ریست کرد.</summary>
    PasswordReset = 4,

    /// <summary>ادمین کاربر را غیرفعال کرد.</summary>
    UserDeactivated = 5,

    /// <summary>نقش‌های کاربر یا دسترسی‌های یک نقش عوض شد (جایگزین LogoutAffectedPanelUsers قدیمی).</summary>
    AccessChanged = 6,

    /// <summary>«خروج اجباری» توسط ادمین.</summary>
    RevokedByAdmin = 7,

    /// <summary>پنتست: کاربر بیش از <c>Login:IdleTimeoutMinutes</c> درخواستی نفرستاد (idle timeout).</summary>
    IdleTimeout = 8,

    /// <summary>User-Agent درخواست با دستگاه ورود فرق داشت (توکن احتمالاً دزدیده شده).</summary>
    DeviceMismatch = 9
}
