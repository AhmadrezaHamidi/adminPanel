using IdentityService.Domain.Authorization;

namespace IdentityService.Domain.Entity;

public partial class RoleEntity
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string PersianTitle { get; set; } = null!;

    public bool IsActive { get; set; }

    /// <summary>توضیحات نقش — طبق طرح پنل مدیریت مجوزها (Figma).</summary>
    public string? Description { get; set; }

    /// <summary>تاریخ ایجاد. رکوردهای قدیمی مقدار NULL دارند.</summary>
    public DateTime? CreatedAt { get; set; }

    public int? CreatedByPanelUserId { get; set; }

    /// <summary>نقش (0) یا گروه (1). هر دو از همین جدول و همین جدول‌های واسط استفاده می‌کنند.</summary>
    public int Kind { get; set; }

    // ── جدید ──

    /// <summary>دامنه‌ای که انتساب این نقش باید داشته باشد (سراسری، شعبه یا شرکت).</summary>
    public AccessScopeType AllowedScopeType { get; set; }

    /// <summary>نقش‌های پیش‌فرض سامانه؛ حذف و تغییر دامنه‌شان ممنوع است.</summary>
    public bool IsSystem { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedByPanelUserId { get; set; }

    /// <summary>کنترل هم‌زمانی: دو ادمین تغییرات هم را بازنویسی نکنند.</summary>
    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<RolePermissionEntity> RolePermissions { get; set; } = new List<RolePermissionEntity>();

    // ──────────

    public virtual ICollection<PanelUserRoleEntity> PanelUserRoles { get; set; } = new List<PanelUserRoleEntity>();

    /// <summary>[منسوخ] بعد از مهاجرت داده به RolePermissions حذف می‌شود (فایل 05).</summary>
    [Obsolete("از RolePermissions استفاده کن. بعد از مهاجرت داده حذف می‌شود.")]
    public virtual ICollection<RolePanelMenuEntity> RolePanelMenus { get; set; } = new List<RolePanelMenuEntity>();
}
