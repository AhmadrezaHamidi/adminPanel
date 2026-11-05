using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Companies.Shared;

/// <summary>عضوهای مشترک Handlerهای این بخش (قبلاً در CompanyHandlers).</summary>
public abstract class CompanyHandlerBase : FacilityPanelHandlerBase
{
    protected CompanyHandlerBase(FacilityHandlerServices services) : base(services)
    {
    }

    /// <summary>کلیدهایی که Dropdown «انتخاب شرکت» را در تب‌های مختلف باز می‌کنند.</summary>
    protected static readonly string[] LookupKeys =
        { K.CompaniesView, K.PersonnelView, K.LoansView, K.ManagerApprovalView, K.CreditApprovalView, K.DashboardView, K.AuditView };

    protected async Task<CompanyDetailsDto> DetailsAsync(CompanyEntity company, CancellationToken ct) =>
        company.ToDetails(await SchemeRepository.Plans.Where(p => p.SchemeId == company.SchemeId).ToListAsync(ct));

    protected static void EnsurePlans(SchemeSettingsEntity settings, IReadOnlyList<int> planIds)
    {
        if (planIds.Any(id => !settings.Plans.Any(p => p.Id == id && p.IsActive)))
            throw new FacilityDomainException("طرح انتخاب‌شده در اطلاعات پایه فعال نیست.");
    }
}
