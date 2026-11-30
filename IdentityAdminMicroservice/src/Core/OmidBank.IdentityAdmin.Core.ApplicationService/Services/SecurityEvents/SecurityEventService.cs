using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.SecurityEvents;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Services.SecurityEvents;

public class SecurityEventService(ISecurityEventsQueryRepository queryRepository) : ISecurityEventService
{
    public async Task<Result<PagedResponse<SecurityEventResponse>>> List(SecurityEventListRequest request, CancellationToken ct) =>
        Result<PagedResponse<SecurityEventResponse>>.Success(await queryRepository.SearchAsync(request, ct));
}
