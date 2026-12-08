namespace OmidBank.BackOffice.Identity.Core.Domain.Permissions;

/// <summary>وضعیت دسترسی.</summary>
public enum EPermissionStatus
{
    /// <summary>به نقش‌هایی که آن را دارند اعمال می‌شود.</summary>
    Active = 1,

    /// <summary>حتی اگر به نقشی داده شده باشد اعمال نمی‌شود.</summary>
    Inactive = 2
}
