using FacilityManagement.Contracts.Services.Storage;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Companies.Commands.UpdateCompany;

public sealed class UpdateCompanyCommandHandler : CompanyHandlerBase, IBaseHandler<UpdateCompanyCommand, BaseMessageResponse<CompanyDetailsDto>>
{
    private readonly IFacilityFileStorage _storage;

    public UpdateCompanyCommandHandler(FacilityHandlerServices services, IFacilityFileStorage storage) : base(services)
    {
        _storage = storage;
    }

    public async Task<BaseMessageResponse<CompanyDetailsDto>> Handle(UpdateCompanyCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.Id, ct, K.CompaniesEdit);
        company.EnsureRowVersion(request.RowVersion);
        var settings = await SettingsAsync(company.SchemeId, ct);
        EnsurePlans(settings, request.PlanIds);

        // طرحی که درخواست فعال دارد از تفاهم‌نامه حذف نمی‌شود
        var removed = company.Plans.Select(p => p.PlanId).Except(request.PlanIds).ToList();
        if (removed.Count > 0 && await LoanRepository.Requests.AnyAsync(l => l.CompanyId == company.Id && removed.Contains(l.PlanId)
                && !LoanRequestRules.ReleasedStatuses.Contains(l.Status), ct))
            throw Invalid("طرحی که درخواست وام فعال دارد را نمی‌توان از تفاهم‌نامه حذف کرد.");

        var before = new { company.Name, company.AgreementNumber, company.AccountNumber, company.ContractDate, company.AccountOpeningDate, company.SalaryFromSepah, Plans = company.Plans.Select(p => p.PlanId).ToList() };
        var beforeData = new CompanyData(company.Name, company.AgreementNumber, company.AccountNumber, company.ContractDate,
            company.AccountOpeningDate, company.SalaryFromSepah, before.Plans);
        var file = await StoreAsync(_storage, request.AgreementFile, FileRules.AgreementExtensions, FileRules.FiveMb, required: false, ct);
        company.Update(new CompanyData(request.Name, request.AgreementNumber, request.AccountNumber, request.ContractDate,
            request.AccountOpeningDate, request.SalaryFromSepah, request.PlanIds), settings.MaxPlansPerCompany, file);
        Log(ChangeLogCategory.Company, "ویرایش شرکت", company.Name, company, before,
            new { company.Name, company.AgreementNumber, company.AccountNumber, company.ContractDate, company.AccountOpeningDate, company.SalaryFromSepah, Plans = company.Plans.Select(p => p.PlanId).ToList() },
            RestoreKinds.CompanyEdit, new CompanyEditRestorePayload(company.Id, company.Version, beforeData.Name, beforeData.AgreementNumber,
                beforeData.AccountNumber, beforeData.ContractDate, beforeData.AccountOpeningDate, beforeData.SalaryFromSepah, beforeData.PlanIds));
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(company.ToDetails(settings.Plans.ToList()));
    }
}
