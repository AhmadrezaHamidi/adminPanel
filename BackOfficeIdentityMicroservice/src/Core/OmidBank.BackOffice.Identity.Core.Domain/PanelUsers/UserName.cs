using System.Text.RegularExpressions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

/// <summary>
/// نام کاربری ورود به پنل (Value Object).
/// قاعده: ۳ تا ۵۰ کاراکتر از حروف لاتین، رقم و <c>. - _</c>؛ طبق پنتست WSTG-AUTH-08 نام‌های پیش‌فرض و
/// قابل حدس (مثل <c>admin</c>) رد می‌شوند.
/// </summary>
public sealed partial record UserName
{
    public const int MaxLength = 50;

    /// <summary>نام‌های رزروشده؛ مقایسه بدون حساسیت به حروف و بدون <c>. - _</c> است، پس <c>Super_Admin</c> هم رد می‌شود.</summary>
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "administrator", "superadmin", "superuser", "root", "sa", "sysadmin", "system",
        "adminpanel", "paneladmin", "webadmin", "test", "user", "guest", "manager", "operator", "support"
    };

    private UserName(string value)
    {
        Value = value;
    }

    /// <summary>نام همان‌طور که کاربر نوشته (بعد از Trim)، برای نمایش.</summary>
    public string Value { get; }

    /// <summary>شکل حروف کوچک؛ کلید یکتا است، پس <c>Ali</c> و <c>ali</c> یک کاربرند.</summary>
    public string Normalized => Normalize(Value);

    /// <summary>ساخت نام کاربری جدید از ورودی فرم؛ نام نامعتبر یا رزروشده خطای دامنه می‌دهد.</summary>
    public static UserName Of(string? value)
    {
        var name = (value ?? string.Empty).Trim();
        if (!Pattern().IsMatch(name))
            throw new UserNameInvalidException();
        if (IsReserved(name))
            throw new UserNameReservedException();

        return new UserName(name);
    }

    /// <summary>بازسازی از دیتابیس بدون اعتبارسنجی دوباره؛ کاربر قدیمی <c>admin</c> باید بارگذاری شود تا بتوان آن را تغییر نام داد.</summary>
    internal static UserName Reconstitute(string value) => new(value);

    /// <summary>Trim و حروف کوچک؛ برای جستجو و یکتایی.</summary>
    public static string Normalize(string value) => value.Trim().ToLowerInvariant();

    /// <summary>آیا نام (بدون <c>. - _</c>) در فهرست نام‌های رزروشده است.</summary>
    public static bool IsReserved(string value) =>
        Reserved.Contains(value.Replace(".", string.Empty).Replace("-", string.Empty).Replace("_", string.Empty));

    public override string ToString() => Value;

    [GeneratedRegex("^[A-Za-z0-9._-]{3,50}$")]
    private static partial Regex Pattern();
}
