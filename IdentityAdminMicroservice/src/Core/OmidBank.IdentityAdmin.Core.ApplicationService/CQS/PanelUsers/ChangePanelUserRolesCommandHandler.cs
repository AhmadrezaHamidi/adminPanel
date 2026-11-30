using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.PanelUsers;

public sealed class ChangePanelUserRolesCommandHandler(IPanelUserService service)
    : IRequestHandler<ChangePanelUserRolesCommand, Result<PanelUserResponse>>
{
    public Task<Result<PanelUserResponse>> Handle(ChangePanelUserRolesCommand command, CancellationToken cancellationToken) =>
        service.ChangeRoles(command.Request, cancellationToken);
}
