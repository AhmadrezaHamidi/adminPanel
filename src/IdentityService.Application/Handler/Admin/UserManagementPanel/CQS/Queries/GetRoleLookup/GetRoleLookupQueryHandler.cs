using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetRoleLookup;

/// <summary>R5 — نقش‌های فعال برای Dropdown فرم کاربر.</summary>
public sealed class GetRoleLookupQueryHandler(IUserManagementReadRepository read)
    : IBaseHandler<GetRoleLookupQuery, BaseMessageResponse<IReadOnlyList<RoleLookupDto>>>
{
    public async Task<BaseMessageResponse<IReadOnlyList<RoleLookupDto>>> Handle(GetRoleLookupQuery request, CancellationToken cancellationToken)
    {
        return UserManagementResult.Ok(await read.GetRoleLookupAsync(request.Kind, cancellationToken));
    }
}
