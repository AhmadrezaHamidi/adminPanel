namespace IdentityService.Domain.Entity;

/// <summary>[جدید] نقش/گروه ← مجوز. جایگزین RolePanelMenuEntity.</summary>
public partial class RolePermissionEntity
{
    public int Id { get; set; }

    public int RoleId { get; set; }

    public int PermissionId { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? CreatedByPanelUserId { get; set; }

    public virtual RoleEntity Role { get; set; } = null!;

    public virtual PermissionEntity Permission { get; set; } = null!;
}
