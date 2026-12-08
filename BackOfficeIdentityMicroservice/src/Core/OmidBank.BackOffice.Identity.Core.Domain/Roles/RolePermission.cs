namespace OmidBank.BackOffice.Identity.Core.Domain.Roles;

/// <summary>دسترسی داده‌شده به یک نقش (Entity داخل Aggregate نقش). داخل نقش با شناسه دسترسی شناخته می‌شود.</summary>
public class RolePermission
{
    public long Id { get; private set; }

    /// <summary>BusinessId دسترسی.</summary>
    public Guid PermissionId { get; private set; }

    private RolePermission()
    {
    }

    /// <summary>فقط از داخل <see cref="Role"/> ساخته می‌شود.</summary>
    internal static RolePermission Grant(Guid permissionId) =>
        new() { PermissionId = BusinessIds.Require(permissionId) };

    internal static RolePermission Reconstitute(long id, Guid permissionId) =>
        new() { Id = id, PermissionId = BusinessIds.Require(permissionId) };
}
