using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

public sealed class LoginOtpCommandHandler(IAuthenticationService service)
    : IRequestHandler<LoginOtpCommand, Result<LoginResponse>>
{
    public Task<Result<LoginResponse>> Handle(LoginOtpCommand command, CancellationToken cancellationToken) =>
        service.VerifyOtp(command.Request, cancellationToken);
}
