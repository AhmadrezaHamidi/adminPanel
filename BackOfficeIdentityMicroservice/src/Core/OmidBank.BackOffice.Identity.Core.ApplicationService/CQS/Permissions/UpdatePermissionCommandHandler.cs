using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Permissions;

public sealed class UpdatePermissionCommandHandler(IPermissionService service)
    : IRequestHandler<UpdatePermissionCommand, Result<PermissionResponse>>
{
    public Task<Result<PermissionResponse>> Handle(UpdatePermissionCommand command, CancellationToken cancellationToken) =>
        service.Update(command.Request, cancellationToken);
}
