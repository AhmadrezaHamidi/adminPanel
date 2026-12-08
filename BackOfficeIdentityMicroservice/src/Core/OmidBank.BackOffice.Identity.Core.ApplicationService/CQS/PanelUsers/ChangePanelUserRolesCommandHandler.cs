using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;

public sealed class ChangePanelUserRolesCommandHandler(IPanelUserService service)
    : IRequestHandler<ChangePanelUserRolesCommand, Result<PanelUserResponse>>
{
    public Task<Result<PanelUserResponse>> Handle(ChangePanelUserRolesCommand command, CancellationToken cancellationToken) =>
        service.ChangeRoles(command.Request, cancellationToken);
}
