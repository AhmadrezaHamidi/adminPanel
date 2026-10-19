using IdentityService.Application.Common;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.SearchRoles;

// داخل namespace: CreateRoleCommand، GetRoleQuery و ... هم‌نامِ نوع‌های فایل‌های تیم (UserManagementPanel/*Handlers.cs) هستند
// و using بالای فایل بعد از namespaceهای دربرگیرنده بررسی می‌شود.
using IdentityService.Application.Contracts.UserManagement;

/// <summary>R4 — جستجوی نقش‌ها/گروه‌ها (Kind از مسیر).</summary>
public sealed class SearchRolesQueryHandler(IUserManagementReadRepository read)
    : IBaseHandler<SearchRolesQuery, BaseMessageResponse<PagedResponse<RoleListItemDto>>>
{
    public async Task<BaseMessageResponse<PagedResponse<RoleListItemDto>>> Handle(SearchRolesQuery request, CancellationToken cancellationToken)
    {
        return UserManagementResult.Ok(await read.SearchRolesAsync(request, cancellationToken));
    }
}
