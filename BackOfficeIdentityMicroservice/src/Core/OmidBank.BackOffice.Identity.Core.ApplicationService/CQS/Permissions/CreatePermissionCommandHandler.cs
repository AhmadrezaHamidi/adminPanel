using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Permissions;

public sealed class CreatePermissionCommandHandler(IPermissionService service)
    : IRequestHandler<CreatePermissionCommand, Result<PermissionResponse>>
{
    public Task<Result<PermissionResponse>> Handle(CreatePermissionCommand command, CancellationToken cancellationToken) =>
        service.Create(command.Request, cancellationToken);
}
