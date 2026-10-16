using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.SearchSecurityAudit;

/// <summary>R10 — لاگ تغییرات کاربران و دسترسی‌ها.</summary>
public sealed class SearchSecurityAuditQueryHandler(IUserManagementReadRepository read)
    : IBaseHandler<SearchSecurityAuditQuery, BaseMessageResponse<PagedResponse<SecurityAuditItemDto>>>
{
    public async Task<BaseMessageResponse<PagedResponse<SecurityAuditItemDto>>> Handle(SearchSecurityAuditQuery request, CancellationToken cancellationToken)
    {
        return UserManagementResult.Ok(await read.SearchSecurityAuditAsync(request, cancellationToken));
    }
}
