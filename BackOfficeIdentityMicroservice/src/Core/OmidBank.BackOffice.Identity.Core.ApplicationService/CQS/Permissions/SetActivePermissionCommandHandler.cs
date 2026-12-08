using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Permissions;

public sealed class SetActivePermissionCommandHandler(IPermissionService service)
    : IRequestHandler<SetActivePermissionCommand, Result<PermissionResponse>>
{
    public Task<Result<PermissionResponse>> Handle(SetActivePermissionCommand command, CancellationToken cancellationToken) =>
        service.SetActive(command.Id, command.IsActive, cancellationToken);
}
