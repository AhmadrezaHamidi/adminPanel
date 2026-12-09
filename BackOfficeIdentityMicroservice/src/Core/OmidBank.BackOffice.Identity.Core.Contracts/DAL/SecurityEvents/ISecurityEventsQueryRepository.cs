using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityAlerts;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Response;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.SecurityEvents;

public interface ISecurityEventsQueryRepository
{
    Task<PagedResponse<SecurityEventResponse>> SearchAsync(SecurityEventListRequest request, CancellationToken ct = default);

    /// <summary>Counts events of the types since <paramref name="since"/>, per IP, per user name, or in total (key = empty).</summary>
    Task<IReadOnlyList<(string Key, int Count)>> CountSinceAsync(
        IReadOnlyCollection<ESecurityEventType> types, EAlertGroup by, DateTime since, CancellationToken ct = default);

    /// <summary>True when an alert event with this reason was already written since <paramref name="since"/>.</summary>
    Task<bool> AlertExistsAsync(string reason, DateTime since, CancellationToken ct = default);
}
