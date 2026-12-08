using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Roles.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Roles.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Roles;

public sealed class CreateRoleCommandHandler(IRoleService service)
    : IRequestHandler<CreateRoleCommand, Result<RoleDetailResponse>>
{
    public Task<Result<RoleDetailResponse>> Handle(CreateRoleCommand command, CancellationToken cancellationToken) =>
        service.Create(command.Request, cancellationToken);
}
