using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Roles;

public sealed class GetRoleQueryHandler(IRoleService service)
    : IRequestHandler<GetRoleQuery, Result<RoleDetailResponse>>
{
    public Task<Result<RoleDetailResponse>> Handle(GetRoleQuery query, CancellationToken cancellationToken) =>
        service.Get(query.Id, cancellationToken);
}
