using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.PanelUsers;

public sealed class ListPanelUsersQueryHandler(IPanelUserService service)
    : IRequestHandler<ListPanelUsersQuery, Result<PagedResponse<PanelUserResponse>>>
{
    public Task<Result<PagedResponse<PanelUserResponse>>> Handle(ListPanelUsersQuery query, CancellationToken cancellationToken) =>
        service.List(query.Request, cancellationToken);
}
