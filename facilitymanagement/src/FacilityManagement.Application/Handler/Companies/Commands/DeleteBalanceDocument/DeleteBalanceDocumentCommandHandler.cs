using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Companies.Commands.DeleteBalanceDocument;

public sealed class DeleteBalanceDocumentCommandHandler : CompanyBalanceHandlerBase, IBaseHandler<DeleteBalanceDocumentCommand, BaseMessageResponse<bool>>
{
    public DeleteBalanceDocumentCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<bool>> Handle(DeleteBalanceDocumentCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesDocumentsDelete);
        var doc = await CompanyRepository.BalanceDocuments.Include(d => d.File).FirstOrDefaultAsync(d => d.Id == request.DocumentId && d.CompanyId == company.Id, ct)
                  ?? throw FacilityDomainException.NotFound("مستند یافت نشد.");
        CompanyRepository.Remove(doc);
        // فقط ردیف مستند پاک می‌شود؛ فایل و ردیف Files می‌ماند، پس بازگردانی ممکن است.
        Log(ChangeLogCategory.Company, "حذف مستند", $"{company.Name}: {doc.File.FileName}" + (doc.Month != null ? $" ({PersianText.Digits(doc.Month)})" : ""), company,
            restoreKind: RestoreKinds.DocumentDelete,
            restorePayload: new DocumentDeleteRestorePayload(company.Id, doc.Month, doc.DocumentTypeId, doc.Description, doc.FileId));
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(true);
    }
}
