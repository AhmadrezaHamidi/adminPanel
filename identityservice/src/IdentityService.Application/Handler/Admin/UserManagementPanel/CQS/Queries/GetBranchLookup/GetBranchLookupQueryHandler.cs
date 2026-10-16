using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetBranchLookup;

/// <summary>R5 — جستجوی شعب. ⚠ منبع داده: تصمیم D6.</summary>
public sealed class GetBranchLookupQueryHandler(IBranchDirectory branches)
    : IBaseHandler<GetBranchLookupQuery, BaseMessageResponse<IReadOnlyList<LookupItemDto>>>
{
    public async Task<BaseMessageResponse<IReadOnlyList<LookupItemDto>>> Handle(GetBranchLookupQuery request, CancellationToken cancellationToken)
    {
        return UserManagementResult.Ok(await branches.SearchAsync(request.Term, cancellationToken));
    }
}
