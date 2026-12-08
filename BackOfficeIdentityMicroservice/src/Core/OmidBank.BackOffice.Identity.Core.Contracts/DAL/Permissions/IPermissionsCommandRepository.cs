using OmidBank.BackOffice.Identity.Core.Domain.Permissions;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;

public interface IPermissionsCommandRepository
{
    Task<Permission?> RetrieveAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<Permission>> RetrieveManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    Task<bool> TitleExistsAsync(string title, Guid? exceptId = null, CancellationToken ct = default);

    Task<bool> KeyExistsAsync(string key, Guid? exceptId = null, CancellationToken ct = default);

    /// <summary>Every permission's parent, by business id: the tree for <c>IPermissionHierarchyPolicy</c>.</summary>
    Task<IReadOnlyDictionary<Guid, Guid?>> RetrieveParentsAsync(CancellationToken ct = default);

    Task InsertAsync(Permission permission, CancellationToken ct = default);

    Task UpdateAsync(Permission permission, CancellationToken ct = default);
}
