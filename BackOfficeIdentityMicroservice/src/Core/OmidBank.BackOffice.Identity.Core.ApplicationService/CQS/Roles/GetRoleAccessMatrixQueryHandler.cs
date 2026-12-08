using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Roles;

public sealed class GetRoleAccessMatrixQueryHandler(IRoleService service)
    : IRequestHandler<GetRoleAccessMatrixQuery, Result<RoleAccessMatrixResponse>>
{
    public Task<Result<RoleAccessMatrixResponse>> Handle(GetRoleAccessMatrixQuery query, CancellationToken cancellationToken) =>
        service.AccessMatrix(cancellationToken);
}
