using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelAccess.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelAccess.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.PanelAccess;

public sealed class ResolvePanelAccessQueryHandler(IPanelAccessService service)
    : IRequestHandler<ResolvePanelAccessQuery, Result<PanelAccessResponse>>
{
    public Task<Result<PanelAccessResponse>> Handle(ResolvePanelAccessQuery query, CancellationToken cancellationToken) =>
        service.Resolve(query.SessionId, query.UserAgent, cancellationToken);
}
