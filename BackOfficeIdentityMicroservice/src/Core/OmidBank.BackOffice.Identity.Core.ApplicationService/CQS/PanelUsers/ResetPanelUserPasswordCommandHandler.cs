using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;

public sealed class ResetPanelUserPasswordCommandHandler(IPanelUserService service)
    : IRequestHandler<ResetPanelUserPasswordCommand, Result<PanelUserResponse>>
{
    public Task<Result<PanelUserResponse>> Handle(ResetPanelUserPasswordCommand command, CancellationToken cancellationToken) =>
        service.ResetPassword(command.Request, cancellationToken);
}
