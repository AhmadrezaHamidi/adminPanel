using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Permissions;

public sealed class SetActivePermissionCommandHandler(IPermissionService service)
    : IRequestHandler<SetActivePermissionCommand, Result<PermissionResponse>>
{
    public Task<Result<PermissionResponse>> Handle(SetActivePermissionCommand command, CancellationToken cancellationToken) =>
        service.SetActive(command.Id, command.IsActive, cancellationToken);
}
