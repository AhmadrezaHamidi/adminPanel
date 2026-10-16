using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetCompanyLookup;

/// <summary>R7 — جستجوی شرکت‌ها از سرویس Facility.</summary>
public sealed class GetCompanyLookupQueryHandler(ICompanyDirectory companies)
    : IBaseHandler<GetCompanyLookupQuery, BaseMessageResponse<IReadOnlyList<LookupItemDto>>>
{
    public async Task<BaseMessageResponse<IReadOnlyList<LookupItemDto>>> Handle(GetCompanyLookupQuery request, CancellationToken cancellationToken)
    {
        return UserManagementResult.Ok(await companies.SearchAsync(request.Term, cancellationToken));
    }
}
