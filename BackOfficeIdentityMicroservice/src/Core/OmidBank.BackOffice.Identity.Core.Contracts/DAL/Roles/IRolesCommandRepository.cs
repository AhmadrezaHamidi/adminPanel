using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;

public interface IRolesCommandRepository
{
    Task<Role?> RetrieveAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<Role>> RetrieveManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>Titles are unique per kind: a role and a group may share a name.</summary>
    Task<bool> TitleExistsAsync(ERoleKind kind, string persianTitle, Guid? exceptId = null, CancellationToken ct = default);

    Task InsertAsync(Role role, CancellationToken ct = default);

    Task UpdateAsync(Role role, CancellationToken ct = default);
}
