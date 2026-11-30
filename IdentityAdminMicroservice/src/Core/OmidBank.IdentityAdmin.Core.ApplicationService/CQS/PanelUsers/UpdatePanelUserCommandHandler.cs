using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.PanelUsers;

public sealed class UpdatePanelUserCommandHandler(IPanelUserService service)
    : IRequestHandler<UpdatePanelUserCommand, Result<PanelUserResponse>>
{
    public Task<Result<PanelUserResponse>> Handle(UpdatePanelUserCommand command, CancellationToken cancellationToken) =>
        service.Update(command.Request, cancellationToken);
}
