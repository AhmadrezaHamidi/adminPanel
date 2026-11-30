using OmidBank.AdminPanel.Core.Domain.Permissions.Exceptions;

namespace OmidBank.AdminPanel.Core.DomainService.Permissions;

public sealed class PermissionHierarchyPolicy : IPermissionHierarchyPolicy
{
    public void EnsureParentAllowed(Guid permissionId, Guid? parentId, IReadOnlyDictionary<Guid, Guid?> parents)
    {
        ArgumentNullException.ThrowIfNull(parents);

        // Walk up from the new parent. Reaching this permission means it would become its own ancestor. The visited
        // set also stops on a cycle that is already in the data, so the walk always ends.
        var visited = new HashSet<Guid>();
        for (var current = parentId; current is { } id; current = parents.GetValueOrDefault(id))
        {
            if (id == permissionId)
                throw new PermissionParentCycleException();
            if (!visited.Add(id))
                return;
        }
    }
}
