using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.PanelUsers;

public sealed class SetActivePanelUserCommandHandler(IPanelUserService service)
    : IRequestHandler<SetActivePanelUserCommand, Result<PanelUserResponse>>
{
    public Task<Result<PanelUserResponse>> Handle(SetActivePanelUserCommand command, CancellationToken cancellationToken) =>
        service.SetActive(command.Id, command.IsActive, cancellationToken);
}
