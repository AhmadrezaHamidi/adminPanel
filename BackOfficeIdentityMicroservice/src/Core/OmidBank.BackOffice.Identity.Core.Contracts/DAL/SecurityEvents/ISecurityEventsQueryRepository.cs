using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Response;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.SecurityEvents;

public interface ISecurityEventsQueryRepository
{
    Task<PagedResponse<SecurityEventResponse>> SearchAsync(SecurityEventListRequest request, CancellationToken ct = default);
}
