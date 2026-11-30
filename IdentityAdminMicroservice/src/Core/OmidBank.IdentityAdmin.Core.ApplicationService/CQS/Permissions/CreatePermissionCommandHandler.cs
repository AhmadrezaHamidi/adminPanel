using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Permissions;

public sealed class CreatePermissionCommandHandler(IPermissionService service)
    : IRequestHandler<CreatePermissionCommand, Result<PermissionResponse>>
{
    public Task<Result<PermissionResponse>> Handle(CreatePermissionCommand command, CancellationToken cancellationToken) =>
        service.Create(command.Request, cancellationToken);
}
