using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;

public sealed class GetPanelUserQueryHandler(IPanelUserService service)
    : IRequestHandler<GetPanelUserQuery, Result<PanelUserResponse>>
{
    public Task<Result<PanelUserResponse>> Handle(GetPanelUserQuery query, CancellationToken cancellationToken) =>
        service.Get(query.Id, cancellationToken);
}
