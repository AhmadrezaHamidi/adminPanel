using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.SearchPermissions;

/// <summary>جستجوی مجوزها (تب دسترسی‌ها).</summary>
public sealed class SearchPermissionsQueryHandler(IUserManagementReadRepository read)
    : IBaseHandler<SearchPermissionsQuery, BaseMessageResponse<PagedResponse<PermissionListItemDto>>>
{
    public async Task<BaseMessageResponse<PagedResponse<PermissionListItemDto>>> Handle(SearchPermissionsQuery request, CancellationToken cancellationToken)
    {
        return UserManagementResult.Ok(await read.SearchPermissionsAsync(request, cancellationToken));
    }
}
