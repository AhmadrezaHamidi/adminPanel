using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.Handler.Companies.Queries.GetCompany;

public sealed class GetCompanyQueryHandler : CompanyHandlerBase, IBaseHandler<GetCompanyQuery, BaseMessageResponse<CompanyDetailsDto>>
{
    public GetCompanyQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<CompanyDetailsDto>> Handle(GetCompanyQuery request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.Id, ct, K.CompaniesView);
        return Ok(await DetailsAsync(company, ct));
    }
}
