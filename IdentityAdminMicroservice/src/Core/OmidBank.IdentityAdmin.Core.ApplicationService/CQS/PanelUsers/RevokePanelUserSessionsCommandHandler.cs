using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Abstractions;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.PanelUsers;

public sealed class RevokePanelUserSessionsCommandHandler(IPanelUserService service)
    : IRequestHandler<RevokePanelUserSessionsCommand, Result<int>>
{
    public Task<Result<int>> Handle(RevokePanelUserSessionsCommand command, CancellationToken cancellationToken) =>
        service.RevokeSessions(command.Id, cancellationToken);
}
