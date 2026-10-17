using IdentityService.Domain.Authorization;

namespace IdentityService.Domain.Entity;

/// <summary>
/// [جدید] انتساب نقش یا گروه به کاربر «همراه دامنه». فایل اصلی PanelUserRoleEntity.cs پروژه دست نمی‌خورد.
/// قبلاً فقط (PanelUserId, RoleId) بود؛ حالا یک نقش می‌تواند در چند دامنه به یک کاربر داده شود
/// و مجوز فقط از انتسابی گرفته می‌شود که دامنه‌اش منبع هدف را پوشش دهد.
/// </summary>
public partial class PanelUserRoleEntity
{
    public AccessScopeType ScopeType { get; set; }

    public string? ScopeId { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? CreatedByPanelUserId { get; set; }

    public AccessScope Scope => AccessScope.From(ScopeType, ScopeId);
}
