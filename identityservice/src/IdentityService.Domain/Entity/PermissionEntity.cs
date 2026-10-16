using IdentityService.Domain.Authorization;

namespace IdentityService.Domain.Entity;

public enum PermissionKind : byte
{
    /// <summary>گره گروه‌بندی در درخت (سرویس یا تب) — خودش دسترسی عملیاتی نمی‌دهد.</summary>
    Group = 0,
    /// <summary>دسترسی دیدن یک تب یا صفحه.</summary>
    View = 1,
    /// <summary>عملیات (دکمه یا سرویس)، مثل ثبت، ویرایش، تأیید.</summary>
    Action = 2,
}

/// <summary>
/// [جدید] کاتالوگ مجوزها، مستقل از منو.
/// قبلاً URL منو نقش کلید دسترسی را داشت؛ حالا منو فقط نمایش است و به یک مجوز اشاره می‌کند.
/// </summary>
public partial class PermissionEntity
{
    public int Id { get; set; }

    /// <summary>کلید پایدار، مثل «admin.users.write». بعد از انتشار تغییر نمی‌کند.</summary>
    public string Key { get; private set; } = null!;

    /// <summary>Admin یا Facility.</summary>
    public string ServiceName { get; set; } = null!;

    public int? ParentId { get; set; }

    public PermissionKind Kind { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual PermissionEntity? Parent { get; set; }

    public virtual ICollection<PermissionEntity> Children { get; set; } = new List<PermissionEntity>();

    public virtual ICollection<RolePermissionEntity> RolePermissions { get; set; } = new List<RolePermissionEntity>();

    public virtual ICollection<PanelUserPermissionEntity> PanelUserPermissions { get; set; } = new List<PanelUserPermissionEntity>();

    public static PermissionEntity Create(string key, string serviceName, PermissionKind kind, string title,
        int? parentId, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new IdentityDomainException(IdentityDomainErrors.InvalidUserData, "کلید مجوز الزامی است.");

        return new PermissionEntity
        {
            Key = key.Trim().ToLowerInvariant(),
            ServiceName = serviceName,
            Kind = kind,
            Title = title,
            ParentId = parentId,
            IsActive = true,
            CreatedAt = now,
        };
    }

    /// <summary>فقط عنوان و توضیح قابل ویرایش از UI است، نه کلید.</summary>
    public void UpdateDisplay(string title, string? description, int sortOrder)
    {
        Title = title;
        Description = description;
        SortOrder = sortOrder;
    }

    /// <summary>
    /// غیرفعال‌سازی به‌جای حذف. فراخواننده باید PermissionVersion همهٔ کاربران دارندهٔ آن را بالا ببرد.
    /// </summary>
    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
