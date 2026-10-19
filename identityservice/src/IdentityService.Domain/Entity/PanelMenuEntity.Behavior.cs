using IdentityService.Domain.Authorization;

namespace IdentityService.Domain.Entity;

/// <summary>نوع ردیف کاتالوگ مجوز، برای نمایش در صفحهٔ «دسترسی‌ها» و ماتریس.</summary>
public enum PermissionKind : byte
{
    /// <summary>ردیف بدون کلید (گروه یا منوی فعلی پروژه).</summary>
    Group = 0,
    /// <summary>تب قابل‌مشاهده (IsInternalMenu = 0).</summary>
    View = 1,
    /// <summary>دکمه یا سرویس زیر یک تب (IsInternalMenu = 1).</summary>
    Action = 2,
}

/// <summary>
/// ردیف PanelMenu با PermissionKey همان «مجوز» است: تب‌ها ردیف نمایشی و دکمه‌ها و سرویس‌ها ردیف فرزند
/// با IsInternalMenu = 1. جدول مجوز جدایی ساخته نمی‌شود.
/// </summary>
public partial class PanelMenuEntity
{
    public PermissionKind Kind => PermissionKey is null ? PermissionKind.Group
        : IsInternalMenu ? PermissionKind.Action : PermissionKind.View;

    /// <summary>سرویس صاحب کلید، از پیشوند آن: facility.* ← Facility، admin.* ← Admin.</summary>
    public string ServiceName => ServiceOf(PermissionKey);

    public static string ServiceOf(string? permissionKey) =>
        permissionKey is null ? "Panel"
        : permissionKey.StartsWith("facility.", StringComparison.OrdinalIgnoreCase) ? "Facility"
        : permissionKey.StartsWith("admin.", StringComparison.OrdinalIgnoreCase) ? "Admin"
        : "Panel";

    public bool IsGrantable => IsActive && PermissionKey is not null;

    public void EnsureGrantable()
    {
        if (PermissionKey is null)
            throw new IdentityDomainException(IdentityDomainErrors.NotAPermission, $"«{Title}» جزو کاتالوگ مجوز نیست.");
        if (!IsActive)
            throw new IdentityDomainException(IdentityDomainErrors.PermissionInactive, $"مجوز «{Title}» غیرفعال است.");
    }

    public void UpdateDisplay(string title, string? description, bool isActive)
    {
        Title = title.Trim();
        Description = description;
        IsActive = isActive;
    }
}
