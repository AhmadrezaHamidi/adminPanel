namespace IdentityService.Domain.Entity;

/// <summary>
/// [تغییر] منو فقط برای نمایش در sidebar است و دیگر نقش «کلید دسترسی» را ندارد.
/// منو وقتی نمایش داده می‌شود که کاربر RequiredPermission را در حداقل یک دامنه داشته باشد.
/// حذف منو هیچ مجوزی را حذف نمی‌کند.
/// </summary>
public partial class PanelMenuEntity
{
    public int Id { get; set; }

    public int? ParentId { get; set; }

    public string Title { get; set; } = null!;

    public string? EnTitle { get; set; }

    public string? Url { get; set; }

    public string? IconName { get; set; }

    public string? ActionName { get; set; }

    public string? ControllerName { get; set; }

    public bool IsRootMenu { get; set; }

    public bool IsInternalMenu { get; set; }

    public DateTime CreationTime { get; set; }

    public bool IsActive { get; set; }

    public string? Description { get; set; }

    // ── جدید ──
    public int? RequiredPermissionId { get; set; }

    public int SortOrder { get; set; }

    public virtual PermissionEntity? RequiredPermission { get; set; }
    // ──────────

    public virtual ICollection<PanelMenuEntity> InverseParent { get; set; } = new List<PanelMenuEntity>();

    public virtual PanelMenuEntity? Parent { get; set; }

    [Obsolete("از RequiredPermission استفاده کن. بعد از مهاجرت داده حذف می‌شود.")]
    public virtual ICollection<RolePanelMenuEntity> RolePanelMenus { get; set; } = new List<RolePanelMenuEntity>();
}
