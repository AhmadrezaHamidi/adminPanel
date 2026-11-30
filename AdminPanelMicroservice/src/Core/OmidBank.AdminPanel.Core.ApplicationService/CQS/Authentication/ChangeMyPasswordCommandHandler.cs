using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Abstractions;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

public sealed class ChangeMyPasswordCommandHandler(IAuthenticationService service)
    : IRequestHandler<ChangeMyPasswordCommand, Result<bool>>
{
    public Task<Result<bool>> Handle(ChangeMyPasswordCommand command, CancellationToken cancellationToken) =>
        service.ChangeMyPassword(command.Request, cancellationToken);
}
