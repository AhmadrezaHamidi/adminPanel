using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Permissions;

public sealed class GetPermissionQueryHandler(IPermissionService service)
    : IRequestHandler<GetPermissionQuery, Result<PermissionResponse>>
{
    public Task<Result<PermissionResponse>> Handle(GetPermissionQuery query, CancellationToken cancellationToken) =>
        service.Get(query.Id, cancellationToken);
}
