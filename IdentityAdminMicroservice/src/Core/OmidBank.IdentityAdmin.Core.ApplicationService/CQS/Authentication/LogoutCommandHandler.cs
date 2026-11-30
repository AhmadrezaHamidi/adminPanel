using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Abstractions;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Authentication;

public sealed class LogoutCommandHandler(IAuthenticationService service)
    : IRequestHandler<LogoutCommand, Result<bool>>
{
    public Task<Result<bool>> Handle(LogoutCommand command, CancellationToken cancellationToken) =>
        service.Logout(cancellationToken);
}
