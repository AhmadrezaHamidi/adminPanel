using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;

public sealed class ListPanelUsersQueryHandler(IPanelUserService service)
    : IRequestHandler<ListPanelUsersQuery, Result<PagedResponse<PanelUserResponse>>>
{
    public Task<Result<PagedResponse<PanelUserResponse>>> Handle(ListPanelUsersQuery query, CancellationToken cancellationToken) =>
        service.List(query.Request, cancellationToken);
}
