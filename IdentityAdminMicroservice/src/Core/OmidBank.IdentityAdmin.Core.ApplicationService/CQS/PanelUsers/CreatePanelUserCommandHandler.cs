using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.PanelUsers;

public sealed class CreatePanelUserCommandHandler(IPanelUserService service)
    : IRequestHandler<CreatePanelUserCommand, Result<PanelUserResponse>>
{
    public Task<Result<PanelUserResponse>> Handle(CreatePanelUserCommand command, CancellationToken cancellationToken) =>
        service.Create(command.Request, cancellationToken);
}
