using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Authentication;

public sealed class LoginOtpCommandHandler(IAuthenticationService service)
    : IRequestHandler<LoginOtpCommand, Result<LoginResponse>>
{
    public Task<Result<LoginResponse>> Handle(LoginOtpCommand command, CancellationToken cancellationToken) =>
        service.VerifyOtp(command.Request, cancellationToken);
}
