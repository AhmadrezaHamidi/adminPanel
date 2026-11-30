using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Authentication;

public sealed class LoginCommandHandler(IAuthenticationService service)
    : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    public Task<Result<LoginResponse>> Handle(LoginCommand command, CancellationToken cancellationToken) =>
        service.Login(command.Request, cancellationToken);
}
