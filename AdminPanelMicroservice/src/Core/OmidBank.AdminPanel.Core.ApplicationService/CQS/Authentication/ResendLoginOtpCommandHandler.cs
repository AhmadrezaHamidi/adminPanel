using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

public sealed class ResendLoginOtpCommandHandler(IAuthenticationService service)
    : IRequestHandler<ResendLoginOtpCommand, Result<LoginResponse>>
{
    public Task<Result<LoginResponse>> Handle(ResendLoginOtpCommand command, CancellationToken cancellationToken) =>
        service.ResendOtp(command.Request, cancellationToken);
}
