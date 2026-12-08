using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;

public sealed class RevokePanelUserSessionsCommandHandler(IPanelUserService service)
    : IRequestHandler<RevokePanelUserSessionsCommand, Result<int>>
{
    public Task<Result<int>> Handle(RevokePanelUserSessionsCommand command, CancellationToken cancellationToken) =>
        service.RevokeSessions(command.Id, cancellationToken);
}
