using IdentityService.Domain.Authorization;

namespace IdentityService.Domain.Entity;

/// <summary>
/// [تغییر] انتساب نقش یا گروه به کاربر «همراه دامنه».
/// قبلاً فقط (PanelUserId, RoleId) بود؛ حالا یک نقش می‌تواند در چند دامنه به یک کاربر داده شود
/// و مجوز فقط از انتسابی گرفته می‌شود که دامنه‌اش منبع هدف را پوشش دهد.
/// </summary>
public partial class PanelUserRoleEntity
{
    public int Id { get; set; }

    public int PanelUserId { get; set; }

    public int RoleId { get; set; }

    // ── جدید ──
    public AccessScopeType ScopeType { get; set; }

    public string? ScopeId { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? CreatedByPanelUserId { get; set; }
    // ──────────

    public virtual PanelUserEntity PanelUser { get; set; } = null!;

    public virtual RoleEntity Role { get; set; } = null!;

    public AccessScope Scope => AccessScope.From(ScopeType, ScopeId);
}
