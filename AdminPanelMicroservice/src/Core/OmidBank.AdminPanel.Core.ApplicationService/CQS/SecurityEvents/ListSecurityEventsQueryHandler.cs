using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.SecurityEvents;

public sealed class ListSecurityEventsQueryHandler(ISecurityEventService service)
    : IRequestHandler<ListSecurityEventsQuery, Result<PagedResponse<SecurityEventResponse>>>
{
    public Task<Result<PagedResponse<SecurityEventResponse>>> Handle(ListSecurityEventsQuery query, CancellationToken cancellationToken) =>
        service.List(query.Request, cancellationToken);
}
