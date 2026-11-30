namespace OmidBank.AdminPanel.Core.DomainService.Permissions;

/// <summary>
/// Domain fix 6: the permission (menu) tree has no cycles. <c>Permission</c> itself only sees its own parent, so it can
/// refuse A→A; A→B→A needs the other permissions and is checked here.
/// </summary>
public interface IPermissionHierarchyPolicy
{
    /// <summary>
    /// Throws <c>PermissionParentCycleException</c> when <paramref name="parentId"/> is <paramref name="permissionId"/>
    /// itself or one of its descendants. <paramref name="parents"/> maps every stored permission to its parent.
    /// </summary>
    void EnsureParentAllowed(Guid permissionId, Guid? parentId, IReadOnlyDictionary<Guid, Guid?> parents);
}
