namespace IdentityService.Domain.Entity;

public partial class PanelUserEntity
{
    public int Id { get; set; }

    /// <summary>⚠ منتظر تصمیم D3: اگر کاربر پنل Person لازم ندارد، int? شود.</summary>
    public int PersonId { get; set; }

    public string UserName { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    /// <summary>[تغییر] اختیاری شد؛ در فرم کاربر سند وجود ندارد.</summary>
    public string? Email { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreationTime { get; set; }

    // ── جدید ──

    /// <summary>نام و نام خانوادگی (۳ تا ۶۰ حرف فارسی).</summary>
    public string? FullName { get; set; }

    /// <summary>کد پرسنلی/کاربری سازمانی (۳ تا ۲۰ حرف و عدد لاتین)، یکتا.</summary>
    public string? UserCode { get; set; }

    /// <summary>
    /// کد شعبهٔ کاربر (جدول ورودی‌ها، فیلد ۲۵۷). فقط اطلاعات پروفایل و «ثبت‌کننده» است؛
    /// دامنهٔ دسترسی از انتساب نقش (PanelUserRole.ScopeId) می‌آید، نه از این فیلد.
    /// </summary>
    public string? BranchCode { get; set; }

    /// <summary>نام شعبهٔ کاربر (در نمونهٔ پنل دستی وارد می‌شود).</summary>
    public string? BranchName { get; set; }

    /// <summary>با هر تغییر مؤثر بر دسترسی +۱ می‌شود؛ نشستی با نسخهٔ قدیمی‌تر رد می‌شود.</summary>
    public int PermissionVersion { get; set; } = 1;

    public DateTime? LastPermissionChangeAt { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedByPanelUserId { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<PanelUserPermissionEntity> PanelUserPermissions { get; set; } = new List<PanelUserPermissionEntity>();

    // ──────────

    public virtual ICollection<PanelUserRoleEntity> PanelUserRoles { get; set; } = new List<PanelUserRoleEntity>();

    public virtual PersonEntity Person { get; set; } = null!;
}
