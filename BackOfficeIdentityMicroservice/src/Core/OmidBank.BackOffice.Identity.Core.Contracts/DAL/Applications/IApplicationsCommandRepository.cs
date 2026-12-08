using OmidBank.BackOffice.Identity.Core.Domain.Applications;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.Applications;

public interface IApplicationsCommandRepository
{
    Task<Application?> RetrieveAsync(Guid businessId, CancellationToken ct = default);

    Task<bool> NameExistsAsync(string applicationName, CancellationToken ct = default);

    Task InsertAsync(Application application, CancellationToken ct = default);

    Task UpdateAsync(Application application, CancellationToken ct = default);

    Task<(IReadOnlyList<Application> Items, int Total)> ListAsync(string? term, bool? isActive, int skip, int take,
        CancellationToken ct = default);
}
