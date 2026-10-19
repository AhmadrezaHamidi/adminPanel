namespace IdentityService.Domain.Entity;

public enum PermissionEffect : byte
{
    Allow = 1,
    Deny = 2,
}

/// <summary>
/// [جدید] دسترسی جدا برای یک کاربر (US-A3 و «نکات تکمیلی» سند): اعطا یا سلب یک ردیف PanelMenu
/// علاوه بر نقش. دامنه ندارد؛ در دامنهٔ خود کاربر اعمال می‌شود. سلب بر اعطا و نقش مقدم است.
/// </summary>
public partial class PanelUserMenuEntity
{
    public int Id { get; set; }

    public int PanelUserId { get; set; }

    public int PanelMenuId { get; set; }

    public PermissionEffect Effect { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? CreatedByPanelUserId { get; set; }

    public virtual PanelUserEntity PanelUser { get; set; } = null!;

    public virtual PanelMenuEntity PanelMenu { get; set; } = null!;
}
