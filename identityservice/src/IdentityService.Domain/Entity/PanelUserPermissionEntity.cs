using IdentityService.Domain.Authorization;

namespace IdentityService.Domain.Entity;

public enum PermissionEffect : byte
{
    Allow = 1,
    Deny = 2,
}

/// <summary>
/// [جدید] اعطا یا سلب مستقیم یک مجوز به یک کاربر، در یک دامنه.
/// Deny بر هر Allow (از نقش یا override) در همان دامنه غلبه می‌کند.
/// </summary>
public partial class PanelUserPermissionEntity
{
    public int Id { get; set; }

    public int PanelUserId { get; set; }

    public int PermissionId { get; set; }

    public PermissionEffect Effect { get; set; }

    public AccessScopeType ScopeType { get; set; }

    public string? ScopeId { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? CreatedByPanelUserId { get; set; }

    public virtual PanelUserEntity PanelUser { get; set; } = null!;

    public virtual PermissionEntity Permission { get; set; } = null!;

    public AccessScope Scope => AccessScope.From(ScopeType, ScopeId);
}
