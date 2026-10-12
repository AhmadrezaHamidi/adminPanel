using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetPermissionTree;

/// <summary>R4، R6 — درخت کامل مجوزها برای چک‌باکس‌ها.</summary>
public sealed class GetPermissionTreeQueryHandler(IUserManagementReadRepository read)
    : IBaseHandler<GetPermissionTreeQuery, BaseMessageResponse<IReadOnlyList<PermissionTreeNodeDto>>>
{
    public async Task<BaseMessageResponse<IReadOnlyList<PermissionTreeNodeDto>>> Handle(GetPermissionTreeQuery request, CancellationToken cancellationToken)
    {
        return UserManagementResult.Ok(await read.GetPermissionTreeAsync(request.ServiceName, cancellationToken));
    }
}
