using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Permissions;

public sealed class CreatePermissionCommandHandler(IPermissionService service)
    : IRequestHandler<CreatePermissionCommand, Result<PermissionResponse>>
{
    public Task<Result<PermissionResponse>> Handle(CreatePermissionCommand command, CancellationToken cancellationToken) =>
        service.Create(command.Request, cancellationToken);
}
