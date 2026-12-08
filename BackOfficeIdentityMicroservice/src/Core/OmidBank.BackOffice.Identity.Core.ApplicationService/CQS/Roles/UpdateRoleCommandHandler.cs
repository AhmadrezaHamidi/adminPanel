using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Roles;

public sealed class UpdateRoleCommandHandler(IRoleService service)
    : IRequestHandler<UpdateRoleCommand, Result<RoleDetailResponse>>
{
    public Task<Result<RoleDetailResponse>> Handle(UpdateRoleCommand command, CancellationToken cancellationToken) =>
        service.Update(command.Request, cancellationToken);
}
