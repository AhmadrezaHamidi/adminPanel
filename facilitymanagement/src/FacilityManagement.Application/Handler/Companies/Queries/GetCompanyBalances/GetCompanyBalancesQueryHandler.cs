using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Companies.Queries.GetCompanyBalances;

public sealed class GetCompanyBalancesQueryHandler : CompanyBalanceHandlerBase, IBaseHandler<GetCompanyBalancesQuery, BaseMessageResponse<CompanyBalancesDto>>
{
    public GetCompanyBalancesQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<CompanyBalancesDto>> Handle(GetCompanyBalancesQuery request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesView);
        return Ok(await BalancesAsync(company, ct));
    }
}
