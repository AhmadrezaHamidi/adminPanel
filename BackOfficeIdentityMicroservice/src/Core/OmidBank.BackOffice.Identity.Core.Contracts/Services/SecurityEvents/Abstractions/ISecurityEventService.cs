using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Response;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;

public interface ISecurityEventService
{
    Task<Result<PagedResponse<SecurityEventResponse>>> List(SecurityEventListRequest request, CancellationToken ct);
}
