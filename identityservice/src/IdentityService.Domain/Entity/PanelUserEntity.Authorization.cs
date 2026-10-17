namespace IdentityService.Domain.Entity;

/// <summary>
/// [جدید] ستون‌هایی که پنل به PanelUser اضافه می‌کند (اسکریپت 02 و 06).
/// فایل اصلی PanelUserEntity.cs پروژه دست نمی‌خورد؛ این فقط partial کنار آن است.
///   - Email در کلاس اصلی string است؛ ستونش با 02 اختیاری شده و در تنظیم EF هم IsRequired(false) است.
///   - PersonId در کلاس اصلی الزامی است (⚠ D3)؛ IPanelUserPersonFactory برای هر کاربر یک Person می‌سازد.
/// </summary>
public partial class PanelUserEntity
{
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
}
