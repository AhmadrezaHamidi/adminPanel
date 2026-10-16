using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetPermission;

/// <summary>جزئیات یک مجوز.</summary>
public sealed class GetPermissionQueryHandler(IUserManagementReadRepository read)
    : IBaseHandler<GetPermissionQuery, BaseMessageResponse<PermissionDetailsDto>>
{
    public async Task<BaseMessageResponse<PermissionDetailsDto>> Handle(GetPermissionQuery request, CancellationToken cancellationToken)
    {
        var dto = await read.GetPermissionAsync(request.Id, cancellationToken);
        return dto is null ? UserManagementResult.NotFound<PermissionDetailsDto>() : UserManagementResult.Ok(dto);
    }
}
