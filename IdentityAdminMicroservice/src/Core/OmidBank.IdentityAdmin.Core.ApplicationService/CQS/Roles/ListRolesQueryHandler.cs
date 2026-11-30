using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Roles;

public sealed class ListRolesQueryHandler(IRoleService service)
    : IRequestHandler<ListRolesQuery, Result<PagedResponse<RoleResponse>>>
{
    public Task<Result<PagedResponse<RoleResponse>>> Handle(ListRolesQuery query, CancellationToken cancellationToken) =>
        service.List(query.Request, cancellationToken);
}
