using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Roles;

public sealed class CreateRoleCommandHandler(IRoleService service)
    : IRequestHandler<CreateRoleCommand, Result<RoleDetailResponse>>
{
    public Task<Result<RoleDetailResponse>> Handle(CreateRoleCommand command, CancellationToken cancellationToken) =>
        service.Create(command.Request, cancellationToken);
}
