using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Roles;

public sealed class CreateRoleCommandHandler(IRoleService service)
    : IRequestHandler<CreateRoleCommand, Result<RoleDetailResponse>>
{
    public Task<Result<RoleDetailResponse>> Handle(CreateRoleCommand command, CancellationToken cancellationToken) =>
        service.Create(command.Request, cancellationToken);
}
