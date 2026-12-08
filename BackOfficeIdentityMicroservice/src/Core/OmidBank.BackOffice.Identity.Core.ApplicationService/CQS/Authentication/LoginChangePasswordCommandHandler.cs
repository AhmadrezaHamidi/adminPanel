using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

public sealed class LoginChangePasswordCommandHandler(IAuthenticationService service)
    : IRequestHandler<LoginChangePasswordCommand, Result<LoginResponse>>
{
    public Task<Result<LoginResponse>> Handle(LoginChangePasswordCommand command, CancellationToken cancellationToken) =>
        service.ChangeTemporaryPassword(command.Request, cancellationToken);
}
