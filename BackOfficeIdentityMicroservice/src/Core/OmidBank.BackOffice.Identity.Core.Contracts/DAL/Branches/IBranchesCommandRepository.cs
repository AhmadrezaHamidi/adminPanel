using OmidBank.BackOffice.Identity.Core.Domain.Branches;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.Branches;

public interface IBranchesCommandRepository
{
    Task<Branch?> RetrieveAsync(Guid businessId, CancellationToken ct = default);

    Task<Branch?> RetrieveByCodeAsync(string code, CancellationToken ct = default);

    Task<bool> CodeExistsAsync(string code, CancellationToken ct = default);

    Task InsertAsync(Branch branch, CancellationToken ct = default);

    Task UpdateAsync(Branch branch, CancellationToken ct = default);

    Task<(IReadOnlyList<Branch> Items, int Total)> ListAsync(string? term, bool? isActive, int skip, int take,
        CancellationToken ct = default);
}
