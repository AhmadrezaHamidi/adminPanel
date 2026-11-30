namespace OmidBank.IdentityAdmin.Core.Domain.Roles;

/// <summary>A permission granted by a role. Identified inside the role by the permission id.</summary>
public class RolePermission
{
    public long Id { get; private set; }

    public Guid PermissionId { get; private set; }

    private RolePermission()
    {
    }

    internal static RolePermission Grant(Guid permissionId) =>
        new() { PermissionId = BusinessIds.Require(permissionId) };

    public static RolePermission Reconstitute(long id, Guid permissionId) =>
        new() { Id = id, PermissionId = BusinessIds.Require(permissionId) };
}
