namespace IdentityService.Domain.Entity;

/// <summary>
/// [جدید] منو فقط برای نمایش در sidebar است و دیگر نقش «کلید دسترسی» را ندارد.
/// منو وقتی نمایش داده می‌شود که کاربر RequiredPermission را در حداقل یک دامنه داشته باشد.
/// حذف منو هیچ مجوزی را حذف نمی‌کند. فایل اصلی PanelMenuEntity.cs پروژه دست نمی‌خورد؛
/// RolePanelMenus کلاس اصلی بعد از مهاجرت داده (فایل 04) استفاده نمی‌شود.
/// </summary>
public partial class PanelMenuEntity
{
    public int? RequiredPermissionId { get; set; }

    public int SortOrder { get; set; }

    public virtual PermissionEntity? RequiredPermission { get; set; }
}
