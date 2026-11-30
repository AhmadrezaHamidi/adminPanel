using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Response;

namespace OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;

public interface ISecurityEventService
{
    Task<Result<PagedResponse<SecurityEventResponse>>> List(SecurityEventListRequest request, CancellationToken ct);
}
