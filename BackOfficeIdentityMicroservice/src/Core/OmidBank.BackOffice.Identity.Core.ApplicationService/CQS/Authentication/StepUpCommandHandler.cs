using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Authentication;

public sealed class StepUpCommandHandler(IAuthenticationService service) : IRequestHandler<StepUpCommand, Result<int>>
{
    public Task<Result<int>> Handle(StepUpCommand command, CancellationToken cancellationToken) =>
        service.StepUp(command.Request, cancellationToken);
}
