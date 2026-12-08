using OmidBank.BackOffice.Identity.Core.Domain.Permissions.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.DomainService.Permissions;

/// <summary>پیاده‌سازی <see cref="IPermissionHierarchyPolicy"/> با پیمایش رو به بالا از والد جدید.</summary>
public sealed class PermissionHierarchyPolicy : IPermissionHierarchyPolicy
{
    public void EnsureParentAllowed(Guid permissionId, Guid? parentId, IReadOnlyDictionary<Guid, Guid?> parents)
    {
        ArgumentNullException.ThrowIfNull(parents);

        // از والد جدید رو به بالا می‌رویم. رسیدن به همین دسترسی یعنی جد خودش می‌شد. مجموعه visited روی حلقه‌ای که از
        // قبل در داده هست هم متوقف می‌شود، پس پیمایش همیشه تمام می‌شود.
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
