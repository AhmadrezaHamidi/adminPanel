using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Roles;

public sealed class GetRoleQueryHandler(IRoleService service)
    : IRequestHandler<GetRoleQuery, Result<RoleDetailResponse>>
{
    public Task<Result<RoleDetailResponse>> Handle(GetRoleQuery query, CancellationToken cancellationToken) =>
        service.Get(query.Id, cancellationToken);
}
