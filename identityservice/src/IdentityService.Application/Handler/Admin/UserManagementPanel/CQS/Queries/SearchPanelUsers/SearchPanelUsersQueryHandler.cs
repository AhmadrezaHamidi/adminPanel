using IdentityService.Application.Common;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.SearchPanelUsers;

// داخل namespace: CreateRoleCommand، GetRoleQuery و ... هم‌نامِ نوع‌های فایل‌های تیم (UserManagementPanel/*Handlers.cs) هستند
// و using بالای فایل بعد از namespaceهای دربرگیرنده بررسی می‌شود.
using IdentityService.Application.Contracts.UserManagement;

/// <summary>R8 — جستجوی کاربران پنل.</summary>
public sealed class SearchPanelUsersQueryHandler(IUserManagementReadRepository read)
    : IBaseHandler<SearchPanelUsersQuery, BaseMessageResponse<PagedResponse<PanelUserListItemDto>>>
{
    public async Task<BaseMessageResponse<PagedResponse<PanelUserListItemDto>>> Handle(SearchPanelUsersQuery request, CancellationToken cancellationToken)
    {
        return UserManagementResult.Ok(await read.SearchPanelUsersAsync(request, cancellationToken));
    }
}
