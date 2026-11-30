using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Response;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Abstractions;

public interface ISecurityEventService
{
    Task<Result<PagedResponse<SecurityEventResponse>>> List(SecurityEventListRequest request, CancellationToken ct);
}
