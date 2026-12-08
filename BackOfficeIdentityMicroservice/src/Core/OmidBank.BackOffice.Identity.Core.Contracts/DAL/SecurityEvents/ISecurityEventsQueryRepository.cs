using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Response;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.AdminPanel.Core.Contracts.DAL.SecurityEvents;

public interface ISecurityEventsQueryRepository
{
    Task<PagedResponse<SecurityEventResponse>> SearchAsync(SecurityEventListRequest request, CancellationToken ct = default);
}
