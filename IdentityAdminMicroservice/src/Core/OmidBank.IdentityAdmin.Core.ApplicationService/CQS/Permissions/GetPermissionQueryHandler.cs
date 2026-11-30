using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Permissions;

public sealed class GetPermissionQueryHandler(IPermissionService service)
    : IRequestHandler<GetPermissionQuery, Result<PermissionResponse>>
{
    public Task<Result<PermissionResponse>> Handle(GetPermissionQuery query, CancellationToken cancellationToken) =>
        service.Get(query.Id, cancellationToken);
}
