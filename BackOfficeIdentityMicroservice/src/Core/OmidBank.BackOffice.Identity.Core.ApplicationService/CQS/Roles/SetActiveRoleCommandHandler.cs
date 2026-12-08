using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Roles;

public sealed class SetActiveRoleCommandHandler(IRoleService service)
    : IRequestHandler<SetActiveRoleCommand, Result<RoleDetailResponse>>
{
    public Task<Result<RoleDetailResponse>> Handle(SetActiveRoleCommand command, CancellationToken cancellationToken) =>
        service.SetActive(command.Id, command.IsActive, cancellationToken);
}
