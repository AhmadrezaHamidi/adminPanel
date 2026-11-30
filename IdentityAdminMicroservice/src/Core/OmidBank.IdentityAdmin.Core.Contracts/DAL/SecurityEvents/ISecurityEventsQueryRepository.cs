using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Response;

namespace OmidBank.IdentityAdmin.Core.Contracts.DAL.SecurityEvents;

public interface ISecurityEventsQueryRepository
{
    Task<PagedResponse<SecurityEventResponse>> SearchAsync(SecurityEventListRequest request, CancellationToken ct = default);
}
