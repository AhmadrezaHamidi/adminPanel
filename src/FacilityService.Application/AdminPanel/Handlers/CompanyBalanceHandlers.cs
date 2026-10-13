using FacilityService.Application.AdminPanel.Contracts;
using FacilityService.Application.AdminPanel.Contracts.Companies;
using FacilityService.Application.AdminPanel.Data;
using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.AdminPanel.Handlers;

/// <summary>میانگین موجودی حساب جاری (US-B4) و مستندات آن (US-B5).</summary>
public sealed class CompanyBalanceHandlers(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time, IFacilityFileStorage storage)
    : FacilityPanelHandlerBase(db, user, time),
      IRequestHandler<GetCompanyBalancesQuery, FacilityBaseMessageResponse<CompanyBalancesDto>>,
      IRequestHandler<UpdateCompanyBalancesCommand, FacilityBaseMessageResponse<CompanyBalancesDto>>,
      IRequestHandler<GetBalanceDocumentsQuery, FacilityBaseMessageResponse<IReadOnlyList<BalanceDocumentDto>>>,
      IRequestHandler<UploadBalanceDocumentsCommand, FacilityBaseMessageResponse<IReadOnlyList<BalanceDocumentDto>>>,
      IRequestHandler<DownloadBalanceDocumentQuery, FacilityBaseMessageResponse<FileUpload>>,
      IRequestHandler<DeleteBalanceDocumentCommand, FacilityBaseMessageResponse<bool>>
{
    public const string RestoreBalances = "balances";

    public async Task<FacilityBaseMessageResponse<CompanyBalancesDto>> Handle(GetCompanyBalancesQuery request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesView);
        return Ok(await BalancesAsync(company, ct));
    }

    public async Task<FacilityBaseMessageResponse<CompanyBalancesDto>> Handle(UpdateCompanyBalancesCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesView, K.CompaniesBalanceEdit);
        Require(K.CompaniesBalanceEdit, company, "فقط کاربر شعبهٔ همین شرکت و ادمین می‌توانند میانگین ثبت کنند.");
        company.EnsureBalancesVersion(request.RowVersion);
        var snapshot = company.BalanceSnapshot();
        var changes = company.SetBalances(request.Months.Select(m => (m.Month, m.AverageBalance)).ToList(), Me, Now);
        if (changes.Count > 0)
        {
            var details = string.Join("، ", changes.Select(c =>
                $"{PersianText.Digits(c.Month)}: {(c.Before is { } b ? PersianText.Number(b) : "—")} ← {(c.After is { } a ? PersianText.Number(a) : "—")}"));
            Log(ChangeLogCategory.Company, "ثبت میانگین موجودی", $"{company.Name}: {details}", company,
                snapshot, company.BalanceSnapshot(), RestoreBalances, new BalancesRestorePayload(company.Id, snapshot));
        }
        await Db.SaveChangesAsync(ct);
        return Ok(await BalancesAsync(company, ct));
    }

    public async Task<FacilityBaseMessageResponse<IReadOnlyList<BalanceDocumentDto>>> Handle(GetBalanceDocumentsQuery request, CancellationToken ct)
    {
        await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesDocumentsView);
        return Ok(await DocumentsAsync(request.CompanyId, request.Month, ct));
    }

    public async Task<FacilityBaseMessageResponse<IReadOnlyList<BalanceDocumentDto>>> Handle(UploadBalanceDocumentsCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesView, K.CompaniesDocumentsUpload);
        Require(K.CompaniesDocumentsUpload, company, "به الصاق مستند برای این شرکت دسترسی ندارید.");
        if (request.Files.Count == 0) throw Invalid("حداقل یک فایل انتخاب کنید.");
        if (request.Month != null && !Jalali.ContractMonths(company.ContractDate).Contains(request.Month))
            throw Invalid($"ماه {PersianText.Digits(request.Month)} در سال جاری قرارداد نیست.");
        await ReasonAsync(request.DocumentTypeId, ReasonType.DocumentType, "نوع مستند را انتخاب کنید.", ct);
        foreach (var f in request.Files)
        {
            var error = FileRules.Validate(f, FileRules.BalanceDocumentExtensions, FileRules.FiveMb, required: true);
            if (error != null) throw Invalid($"«{f.FileName}»: {error}");
        }
        foreach (var f in request.Files)
        {
            var stored = await StoreAsync(storage, f, FileRules.BalanceDocumentExtensions, FileRules.FiveMb, required: true, ct);
            Db.BalanceDocuments.Add(new BalanceDocument(company.Id, request.Month, request.DocumentTypeId, request.Description?.Trim(), stored!));
        }
        Log(ChangeLogCategory.Company, "الصاق مستند", $"{company.Name}: {string.Join("، ", request.Files.Select(f => f.FileName))}", company);
        await Db.SaveChangesAsync(ct);
        return Ok(await DocumentsAsync(company.Id, request.Month, ct));
    }

    public async Task<FacilityBaseMessageResponse<FileUpload>> Handle(DownloadBalanceDocumentQuery request, CancellationToken ct)
    {
        await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesDocumentsView);
        var doc = await Db.BalanceDocuments.Include(d => d.File).FirstOrDefaultAsync(d => d.Id == request.DocumentId && d.CompanyId == request.CompanyId, ct)
                  ?? throw FacilityDomainException.NotFound("مستند یافت نشد.");
        return Ok(await ReadAsync(storage, doc.File, ct));
    }

    public async Task<FacilityBaseMessageResponse<bool>> Handle(DeleteBalanceDocumentCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesDocumentsDelete);
        var doc = await Db.BalanceDocuments.Include(d => d.File).FirstOrDefaultAsync(d => d.Id == request.DocumentId && d.CompanyId == company.Id, ct)
                  ?? throw FacilityDomainException.NotFound("مستند یافت نشد.");
        Db.BalanceDocuments.Remove(doc);
        Log(ChangeLogCategory.Company, "حذف مستند", $"{company.Name}: {doc.File.FileName}", company);
        await Db.SaveChangesAsync(ct);
        return Ok(true);
    }

    private async Task<CompanyBalancesDto> BalancesAsync(Company company, CancellationToken ct)
    {
        var settings = await SettingsAsync(company.SchemeId, ct);
        var totalAllocated = (await AllocatedByPlanAsync(company.Id, ct)).Values.Sum();
        var remaining = CreditRules.RemainingByMonth(settings, company, PlansOf(company, settings), totalAllocated);
        var docCounts = await Db.BalanceDocuments.Where(d => d.CompanyId == company.Id && d.Month != null)
            .GroupBy(d => d.Month!).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var months = Jalali.ContractMonths(company.ContractDate).Select(m =>
        {
            var row = company.Balances.FirstOrDefault(b => b.Month == m);
            var docs = docCounts.GetValueOrDefault(m);
            return new MonthlyBalanceDto(m, row?.Amount, row != null ? remaining[m] : null, docs, docs > 0, row?.EditedBy.ToDto(), row?.EditedAt);
        }).ToList();
        return new CompanyBalancesDto(company.Id, months, company.BalancesVersion.ToString());
    }

    private async Task<IReadOnlyList<BalanceDocumentDto>> DocumentsAsync(long companyId, string? month, CancellationToken ct)
    {
        var docs = await Db.BalanceDocuments.Include(d => d.File)
            .Where(d => d.CompanyId == companyId && (month == null || d.Month == month)).OrderByDescending(d => d.Id).ToListAsync(ct);
        var typeIds = docs.Select(d => d.DocumentTypeId).Distinct().ToList();
        var types = await Db.Reasons.Where(r => typeIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.Title, ct);
        return docs.Select(d => new BalanceDocumentDto(d.Id, d.Month, types.GetValueOrDefault(d.DocumentTypeId, ""), d.Description, d.File.ToDto())).ToList();
    }
}

/// <summary>آنچه برای بازگردانی میانگین‌ها در گزارش تغییرات نگه داشته می‌شود.</summary>
public sealed record BalancesRestorePayload(long CompanyId, IReadOnlyDictionary<string, long> Balances);
