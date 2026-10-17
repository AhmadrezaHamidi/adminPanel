using IdentityService.Domain.Authorization;

namespace IdentityService.Domain.Entity;

/// <summary>
/// [جدید] ستون‌هایی که پنل به Role اضافه می‌کند (اسکریپت 02). فایل اصلی RoleEntity.cs پروژه دست نمی‌خورد.
/// RolePanelMenus کلاس اصلی منسوخ است: بعد از مهاجرت داده به RolePermissions (فایل 04) استفاده نمی‌شود.
/// </summary>
public partial class RoleEntity
{
    /// <summary>دامنه‌ای که انتساب این نقش باید داشته باشد (سراسری، شعبه یا شرکت).</summary>
    public AccessScopeType AllowedScopeType { get; set; }

    /// <summary>نقش‌های پیش‌فرض سامانه؛ حذف و تغییر دامنه‌شان ممنوع است.</summary>
    public bool IsSystem { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedByPanelUserId { get; set; }

    /// <summary>کنترل هم‌زمانی: دو ادمین تغییرات هم را بازنویسی نکنند.</summary>
    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<RolePermissionEntity> RolePermissions { get; set; } = new List<RolePermissionEntity>();
}
