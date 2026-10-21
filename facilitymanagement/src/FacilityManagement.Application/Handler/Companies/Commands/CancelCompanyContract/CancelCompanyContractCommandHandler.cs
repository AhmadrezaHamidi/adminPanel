using FacilityManagement.Contracts.Services.Storage;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Companies.Commands.CancelCompanyContract;

public sealed class CancelCompanyContractCommandHandler : CompanyHandlerBase, IBaseHandler<CancelCompanyContractCommand, BaseMessageResponse<CompanyDetailsDto>>
{
    private readonly IFacilityFileStorage _storage;

    public CancelCompanyContractCommandHandler(FacilityHandlerServices services, IFacilityFileStorage storage) : base(services)
    {
        _storage = storage;
    }

    public async Task<BaseMessageResponse<CompanyDetailsDto>> Handle(CancelCompanyContractCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.Id, ct, K.CompaniesView, K.CompaniesContractCancel);
        Require(K.CompaniesContractCancel, company, "به لغو قرارداد این شرکت دسترسی ندارید.");
        var reason = await ReasonAsync(request.ReasonId, ReasonType.ContractCancel, company.SchemeId, "انتخاب دلیل لغو الزامی است.", ct);
        var letter = await StoreAsync(_storage, request.LetterFile, FileRules.LetterExtensions, FileRules.FiveMb, required: true, ct);
        company.Cancel(request.CancelDate, reason, request.Description, letter!, Me, Now, Today);
        Log(ChangeLogCategory.Company, "لغو قرارداد", $"لغو قرارداد شرکت: {company.Name} — {reason.Title}", company,
            new { status = CompanyStatus.Active }, new { status = CompanyStatus.Cancelled });
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(await DetailsAsync(company, ct));
    }
}
