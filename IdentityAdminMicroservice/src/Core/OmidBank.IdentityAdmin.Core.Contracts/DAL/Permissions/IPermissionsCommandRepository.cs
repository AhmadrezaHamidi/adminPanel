using OmidBank.IdentityAdmin.Core.Domain.Permissions;

namespace OmidBank.IdentityAdmin.Core.Contracts.DAL.Permissions;

public interface IPermissionsCommandRepository
{
    Task<Permission?> RetrieveAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<Permission>> RetrieveManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    Task<bool> TitleExistsAsync(string title, Guid? exceptId = null, CancellationToken ct = default);

    Task<bool> KeyExistsAsync(string key, Guid? exceptId = null, CancellationToken ct = default);

    Task InsertAsync(Permission permission, CancellationToken ct = default);

    Task UpdateAsync(Permission permission, CancellationToken ct = default);
}
