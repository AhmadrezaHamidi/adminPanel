using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Permissions;

public sealed class ListPermissionsQueryHandler(IPermissionService service)
    : IRequestHandler<ListPermissionsQuery, Result<PagedResponse<PermissionResponse>>>
{
    public Task<Result<PagedResponse<PermissionResponse>>> Handle(ListPermissionsQuery query, CancellationToken cancellationToken) =>
        service.List(query.Request, cancellationToken);
}
