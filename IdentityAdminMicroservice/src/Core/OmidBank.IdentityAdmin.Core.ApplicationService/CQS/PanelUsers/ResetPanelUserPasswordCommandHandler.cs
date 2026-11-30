using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.PanelUsers;

public sealed class ResetPanelUserPasswordCommandHandler(IPanelUserService service)
    : IRequestHandler<ResetPanelUserPasswordCommand, Result<PanelUserResponse>>
{
    public Task<Result<PanelUserResponse>> Handle(ResetPanelUserPasswordCommand command, CancellationToken cancellationToken) =>
        service.ResetPassword(command.Request, cancellationToken);
}
