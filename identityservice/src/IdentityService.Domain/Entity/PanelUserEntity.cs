


namespace IdentityService.Domain.Entity;

public partial class PanelUserEntity
{
    public int Id { get; set; }

    public int PersonId { get; set; }

    public string UserName { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string Email { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTime CreationTime { get; set; }

    /// <summary>کد کاربر (فرم «تعریف کاربر» سند)</summary>
    public string? UserCode { get; set; }

    /// <summary>کد شعبهٔ کاربر؛ برای نقش شعبه همین دامنهٔ داده است (فقط شرکت‌های همین شعبه)</summary>
    public string? BranchCode { get; set; }

    public string? BranchName { get; set; }

    /// <summary>شناسهٔ شرکت در Facility؛ برای نقش شرکت (مدیر و منابع انسانی) همین دامنهٔ داده است</summary>
    public string? CompanyId { get; set; }

    /// <summary>بعد از ریست رمز یا ساخت کاربر توسط ادمین: تا رمز را عوض نکند هیچ کلید دسترسی ندارد (پنتست WSTG-AUTH-03).</summary>
    public bool MustChangePassword { get; set; }

    /// <summary>راز TOTP، رمزشده با AES-GCM (کلید در تنظیمات، نه دیتابیس). null یعنی ثبت نشده (پنتست WSTG-AUTH-06).</summary>
    public string? TotpSecret { get; set; }

    /// <summary>بعد از تأیید اولین کد true می‌شود؛ از آن به بعد ورود بدون کد TOTP ممکن نیست.</summary>
    public bool TotpEnabled { get; set; }

    public virtual ICollection<PanelUserRoleEntity> PanelUserRoles { get; set; } = new List<PanelUserRoleEntity>();

    public virtual PersonEntity Person { get; set; } = null!;
}
