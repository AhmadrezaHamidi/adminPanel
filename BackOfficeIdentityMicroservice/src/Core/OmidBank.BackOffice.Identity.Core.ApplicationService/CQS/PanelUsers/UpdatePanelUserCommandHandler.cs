using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;

public sealed class UpdatePanelUserCommandHandler(IPanelUserService service)
    : IRequestHandler<UpdatePanelUserCommand, Result<PanelUserResponse>>
{
    public Task<Result<PanelUserResponse>> Handle(UpdatePanelUserCommand command, CancellationToken cancellationToken) =>
        service.Update(command.Request, cancellationToken);
}
