using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelAccess;

public sealed class ResolvePanelAccessQueryHandler(IPanelAccessService service)
    : IRequestHandler<ResolvePanelAccessQuery, Result<PanelAccessResponse>>
{
    public Task<Result<PanelAccessResponse>> Handle(ResolvePanelAccessQuery query, CancellationToken cancellationToken) =>
        service.Resolve(query.SessionId, query.UserAgent, cancellationToken);
}
