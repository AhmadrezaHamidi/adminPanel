using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using FacilityService.Contracts.Common;
using FacilityService.Contracts.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.Handler.Companies.Commands.UpdateCompanyBalances;

public sealed class UpdateCompanyBalancesCommandHandler(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time)
    : CompanyBalanceHandlerBase(db, user, time), IRequestHandler<UpdateCompanyBalancesCommand, FacilityBaseMessageResponse<CompanyBalancesDto>>
{
    public async Task<FacilityBaseMessageResponse<CompanyBalancesDto>> Handle(UpdateCompanyBalancesCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesView, K.CompaniesBalanceEdit);
        Require(K.CompaniesBalanceEdit, company, "فقط کاربر شعبهٔ همین شرکت و ادمین می‌توانند میانگین ثبت کنند.");
        company.EnsureBalancesVersion(request.RowVersion);
        company.SetBalances(request.Months.Select(m => (m.Month, m.AverageBalance)).ToList(), Me, Now);
        await Db.SaveChangesAsync(ct);
        return Ok(await BalancesAsync(company, ct));
    }
}
