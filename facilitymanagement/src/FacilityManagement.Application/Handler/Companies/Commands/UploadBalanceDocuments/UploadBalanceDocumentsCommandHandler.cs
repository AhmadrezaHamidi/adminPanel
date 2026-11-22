using FacilityManagement.Contracts.Services.Storage;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Companies.Commands.UploadBalanceDocuments;

public sealed class UploadBalanceDocumentsCommandHandler : CompanyBalanceHandlerBase, IBaseHandler<UploadBalanceDocumentsCommand, BaseMessageResponse<IReadOnlyList<BalanceDocumentDto>>>
{
    private readonly IFacilityFileStorage _storage;

    public UploadBalanceDocumentsCommandHandler(FacilityHandlerServices services, IFacilityFileStorage storage) : base(services)
    {
        _storage = storage;
    }

    public async Task<BaseMessageResponse<IReadOnlyList<BalanceDocumentDto>>> Handle(UploadBalanceDocumentsCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesView, K.CompaniesDocumentsUpload);
        Require(K.CompaniesDocumentsUpload, company, "به الصاق مستند برای این شرکت دسترسی ندارید.");
        if (request.Files.Count == 0) throw Invalid("حداقل یک فایل انتخاب کنید.");
        if (request.Month != null && !Jalali.ContractMonths(company.ContractDate, Today).Contains(request.Month))
            throw Invalid($"ماه {PersianText.Digits(request.Month)} در سال جاری قرارداد نیست.");
        await ReasonAsync(request.DocumentTypeId, ReasonType.DocumentType, company.SchemeId, "نوع مستند را انتخاب کنید.", ct);
        foreach (var f in request.Files)
        {
            var error = FileRules.Validate(f, FileRules.BalanceDocumentExtensions, FileRules.FiveMb, required: true);
            if (error != null) throw Invalid($"«{SafeFileName.Of(f.FileName)}»: {error}");
        }
        foreach (var f in request.Files)
        {
            var stored = await StoreAsync(_storage, f, FileRules.BalanceDocumentExtensions, FileRules.FiveMb, required: true, ct);
            CompanyRepository.Add(BalanceDocumentRules.Create(company.Id, request.Month, request.DocumentTypeId, request.Description?.Trim(), stored!));
        }
        Log(ChangeLogCategory.Company, "الصاق مستند", $"{company.Name}: {string.Join("، ", request.Files.Select(f => SafeFileName.Of(f.FileName)))}", company);
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(await DocumentsAsync(company.Id, request.Month, ct));
    }
}
