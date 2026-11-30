namespace OmidBank.AdminPanel.Core.Domain.PanelUsers;

/// <summary>پورت دامنه برای هش رمز؛ پیاده‌سازی bcrypt (cost 12) در Infrastructure.Services است.</summary>
public interface IPasswordHasher
{
    /// <summary>هش bcrypt رمز جدید.</summary>
    PasswordHash Hash(PlainPassword password);

    /// <summary>
    /// برای رمز خالی <c>false</c>. اگر هش نباشد (کاربر ناموجود) باز هم به اندازه یک بررسی واقعی زمان می‌برد تا
    /// از زمان پاسخ نتوان فهمید نام کاربری وجود دارد یا نه.
    /// </summary>
    bool Verify(string? password, PasswordHash? hash);

    /// <summary>برای هش قدیمی (غیر bcrypt) <c>true</c> است؛ بعد از ورود موفق باید جایگزین شود.</summary>
    bool NeedsRehash(PasswordHash hash);
}
