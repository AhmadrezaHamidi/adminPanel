using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Permissions;

public sealed class ListPermissionsQueryHandler(IPermissionService service)
    : IRequestHandler<ListPermissionsQuery, Result<PagedResponse<PermissionResponse>>>
{
    public Task<Result<PagedResponse<PermissionResponse>>> Handle(ListPermissionsQuery query, CancellationToken cancellationToken) =>
        service.List(query.Request, cancellationToken);
}
