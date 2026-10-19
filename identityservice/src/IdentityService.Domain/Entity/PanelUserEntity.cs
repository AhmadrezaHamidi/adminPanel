


namespace IdentityService.Domain.Entity;

public partial class PanelUserEntity
{
    public int Id { get; set; }

    public int PersonId { get; set; }

    public string UserName { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    /// <summary>[تغییر] اختیاری شد؛ فرم «تعریف کاربر» سند ایمیل ندارد. یکتایی فقط بین ایمیل‌های پرشدهٔ کاربران فعال.</summary>
    public string? Email { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreationTime { get; set; }

    // ── [جدید] فیلدهای فرم «تعریف کاربر» سند ──

    /// <summary>نام و نام خانوادگی (۳ تا ۶۰ حرف فارسی).</summary>
    public string? FullName { get; set; }

    /// <summary>کد کاربر (۳ تا ۲۰ حرف و عدد لاتین)، یکتا.</summary>
    public string? UserCode { get; set; }

    /// <summary>کد شعبهٔ کاربر. برای نقش با دامنهٔ «شعبه»، همین کد دامنهٔ داده است.</summary>
    public string? BranchCode { get; set; }

    public string? BranchName { get; set; }

    /// <summary>شناسهٔ شرکت در Facility؛ فقط برای نقش با دامنهٔ «شرکت» (مدیر و منابع انسانی شرکت).</summary>
    public string? CompanyId { get; set; }

    /// <summary>[جدید] اعطا یا سلب جدا برای همین کاربر، روی ردیف‌های PanelMenu.</summary>
    public virtual ICollection<PanelUserMenuEntity> PanelUserMenus { get; set; } = new List<PanelUserMenuEntity>();

    // ──────────

    public virtual ICollection<PanelUserRoleEntity> PanelUserRoles { get; set; } = new List<PanelUserRoleEntity>();

    public virtual PersonEntity Person { get; set; } = null!;
}
