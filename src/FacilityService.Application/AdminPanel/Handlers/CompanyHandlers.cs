using FacilityService.Application.AdminPanel.Contracts;
using FacilityService.Application.AdminPanel.Contracts.Companies;
using FacilityService.Application.AdminPanel.Data;
using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.AdminPanel.Handlers;

/// <summary>تب «مدیریت شرکت‌ها» — US-B1..B6. دامنه: کاربر شعبه فقط شرکت‌های شعبهٔ خود، نقش‌های شرکت فقط همان شرکت.</summary>
public sealed class CompanyHandlers(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time, IFacilityFileStorage storage)
    : FacilityPanelHandlerBase(db, user, time),
      IRequestHandler<SearchCompaniesQuery, FacilityBaseMessageResponse<CompanySearchResultDto>>,
      IRequestHandler<GetCompanyLookupQuery, FacilityBaseMessageResponse<IReadOnlyList<FacilityLookupItemDto>>>,
      IRequestHandler<GetCompanyQuery, FacilityBaseMessageResponse<CompanyDetailsDto>>,
      IRequestHandler<CreateCompanyCommand, FacilityBaseMessageResponse<CompanyDetailsDto>>,
      IRequestHandler<UpdateCompanyCommand, FacilityBaseMessageResponse<CompanyDetailsDto>>,
      IRequestHandler<DeleteCompanyCommand, FacilityBaseMessageResponse<bool>>,
      IRequestHandler<CancelCompanyContractCommand, FacilityBaseMessageResponse<CompanyDetailsDto>>,
      IRequestHandler<DownloadAgreementFileQuery, FacilityBaseMessageResponse<FileUpload>>
{
    /// <summary>کلیدهایی که Dropdown «انتخاب شرکت» را در تب‌های مختلف باز می‌کنند.</summary>
    private static readonly string[] LookupKeys =
        [K.CompaniesView, K.PersonnelView, K.LoansView, K.ManagerApprovalView, K.CreditApprovalView, K.DashboardView, K.AuditView];

    public async Task<FacilityBaseMessageResponse<CompanySearchResultDto>> Handle(SearchCompaniesQuery request, CancellationToken ct)
    {
        var scoped = ScopedCompanies(K.CompaniesView);
        var activeCount = await scoped.CountAsync(c => c.Status == CompanyStatus.Active, ct);
        var registeredCount = await scoped.CountAsync(ct);

        var query = scoped;
        var term = request.Term?.Trim();
        if (!string.IsNullOrEmpty(term))
            query = query.Where(c => c.Name.Contains(term) || c.NationalId.Contains(term) || c.AgreementNumber.Contains(term));
        if (request.Status != null) query = query.Where(c => c.Status == request.Status);
        // فیلتر شعبه برای ادمین/دیجیتال؛ برای کاربر شعبه دامنه از قبل اعمال شده و این فقط محدودتر می‌کند
        if (!string.IsNullOrWhiteSpace(request.BranchCode)) query = query.Where(c => c.BranchCode == request.BranchCode);

        var (page, size) = Paging(request.Page, request.PageSize);
        var total = await query.CountAsync(ct);
        var items = await query.Include(c => c.Plans).OrderByDescending(c => c.Id).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return Ok(new CompanySearchResultDto(Page(items.Select(c => c.ToListItem()).ToList(), total, page, size), activeCount, registeredCount));
    }

    public async Task<FacilityBaseMessageResponse<IReadOnlyList<FacilityLookupItemDto>>> Handle(GetCompanyLookupQuery request, CancellationToken ct)
    {
        var term = request.Term?.Trim();
        var found = new Dictionary<long, string>();
        foreach (var key in LookupKeys.Where(Permissions.HasAnywhere))
        {
            var q = ScopedCompanies(key);
            if (request.ActiveOnly) q = q.Where(c => c.Status == CompanyStatus.Active);
            if (!string.IsNullOrEmpty(term)) q = q.Where(c => c.Name.Contains(term));
            foreach (var c in await q.OrderBy(c => c.Name).Take(100).Select(c => new { c.Id, c.Name }).ToListAsync(ct))
                found.TryAdd(c.Id, c.Name);
        }
        return Ok<IReadOnlyList<FacilityLookupItemDto>>(found.OrderBy(x => x.Value).Select(x => new FacilityLookupItemDto(x.Key.ToString(), x.Value)).ToList());
    }

    public async Task<FacilityBaseMessageResponse<CompanyDetailsDto>> Handle(GetCompanyQuery request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.Id, ct, K.CompaniesView);
        return Ok(await DetailsAsync(company, ct));
    }

    public async Task<FacilityBaseMessageResponse<CompanyDetailsDto>> Handle(CreateCompanyCommand request, CancellationToken ct)
    {
        // ادمین/دیجیتال (دامنهٔ سراسری) می‌توانند شعبه را تعیین کنند؛ کاربر شعبه همیشه شعبهٔ خودش
        var isGlobal = Permissions.Can(K.CompaniesCreate, FacilityResource.None);
        var branchCode = (isGlobal && !string.IsNullOrWhiteSpace(request.BranchCode) ? request.BranchCode : User.BranchCode)?.Trim();
        if (string.IsNullOrEmpty(branchCode)) throw Invalid("کد شعبهٔ شرکت مشخص نیست؛ کد شعبه را وارد کنید.");
        if (!Permissions.Can(K.CompaniesCreate, new FacilityResource(branchCode, null)))
            throw FacilityDomainException.Forbidden("فقط برای شعبهٔ خودتان می‌توانید شرکت ثبت کنید.");

        if (!await Db.Schemes.AnyAsync(s => s.Id == request.SchemeId && s.IsActive, ct)) throw Invalid("طرح انتخاب‌شده معتبر نیست.");
        var settings = await SettingsAsync(request.SchemeId, ct);
        EnsurePlans(settings, request.PlanIds);
        if (await Db.Companies.AnyAsync(c => c.DeletedAt == null && c.NationalId == request.NationalId, ct))
            throw Invalid("شرکتی با این شناسهٔ ملی ثبت شده است.");

        var file = await StoreAsync(storage, request.AgreementFile, FileRules.AgreementExtensions, FileRules.FiveMb, required: false, ct);
        var company = Company.Create(request.SchemeId, request.NationalId, branchCode,
            new CompanyData(request.Name, request.AgreementNumber, request.AccountNumber, request.ContractDate, request.AccountOpeningDate,
                request.SalaryFromSepah, request.PlanIds),
            settings.MaxPlansPerCompany, Me, Now, file);
        Db.Companies.Add(company);
        Log(ChangeLogCategory.Company, "ثبت شرکت", $"ثبت شرکت جدید: {company.Name}", company);
        await Db.SaveChangesAsync(ct);
        return Ok(company.ToDetails(settings.Plans));
    }

    public async Task<FacilityBaseMessageResponse<CompanyDetailsDto>> Handle(UpdateCompanyCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.Id, ct, K.CompaniesEdit);
        company.EnsureRowVersion(request.RowVersion);
        var settings = await SettingsAsync(company.SchemeId, ct);
        EnsurePlans(settings, request.PlanIds);

        // طرحی که درخواست فعال دارد از تفاهم‌نامه حذف نمی‌شود
        var removed = company.Plans.Select(p => p.PlanId).Except(request.PlanIds).ToList();
        if (removed.Count > 0 && await Db.LoanRequests.AnyAsync(l => l.CompanyId == company.Id && removed.Contains(l.PlanId)
                && !LoanRequest.ReleasedStatuses.Contains(l.Status), ct))
            throw Invalid("طرحی که درخواست وام فعال دارد را نمی‌توان از تفاهم‌نامه حذف کرد.");

        var before = new { company.Name, company.AgreementNumber, company.AccountNumber, company.ContractDate, company.AccountOpeningDate, company.SalaryFromSepah, Plans = company.Plans.Select(p => p.PlanId).ToList() };
        var file = await StoreAsync(storage, request.AgreementFile, FileRules.AgreementExtensions, FileRules.FiveMb, required: false, ct);
        company.Update(new CompanyData(request.Name, request.AgreementNumber, request.AccountNumber, request.ContractDate,
            request.AccountOpeningDate, request.SalaryFromSepah, request.PlanIds), settings.MaxPlansPerCompany, file);
        Log(ChangeLogCategory.Company, "ویرایش شرکت", company.Name, company, before,
            new { company.Name, company.AgreementNumber, company.AccountNumber, company.ContractDate, company.AccountOpeningDate, company.SalaryFromSepah, Plans = company.Plans.Select(p => p.PlanId).ToList() });
        await Db.SaveChangesAsync(ct);
        return Ok(company.ToDetails(settings.Plans));
    }

    public async Task<FacilityBaseMessageResponse<bool>> Handle(DeleteCompanyCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.Id, ct, K.CompaniesDelete);
        if (await Db.LoanRequests.AnyAsync(l => l.CompanyId == company.Id && l.Status == LoanRequestStatus.Approved, ct))
            throw Invalid("شرکتی که درخواست تأییدشده دارد حذف نمی‌شود؛ قرارداد را لغو کنید.");
        company.Delete(request.Description, Now);
        Log(ChangeLogCategory.Company, "حذف شرکت", $"{company.Name} — {request.Description.Trim()}", company);
        await Db.SaveChangesAsync(ct);
        return Ok(true);
    }

    public async Task<FacilityBaseMessageResponse<CompanyDetailsDto>> Handle(CancelCompanyContractCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.Id, ct, K.CompaniesView, K.CompaniesContractCancel);
        Require(K.CompaniesContractCancel, company, "به لغو قرارداد این شرکت دسترسی ندارید.");
        var reason = await ReasonAsync(request.ReasonId, ReasonType.ContractCancel, "انتخاب دلیل لغو الزامی است.", ct);
        var letter = await StoreAsync(storage, request.LetterFile, FileRules.LetterExtensions, FileRules.FiveMb, required: true, ct);
        company.Cancel(request.CancelDate, reason, request.Description, letter!, Me, Now, Today);
        Log(ChangeLogCategory.Company, "لغو قرارداد", $"لغو قرارداد شرکت: {company.Name} — {reason.Title}", company,
            new { status = CompanyStatus.Active }, new { status = CompanyStatus.Cancelled });
        await Db.SaveChangesAsync(ct);
        return Ok(await DetailsAsync(company, ct));
    }

    public async Task<FacilityBaseMessageResponse<FileUpload>> Handle(DownloadAgreementFileQuery request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesView);
        if (company.AgreementFile == null) throw FacilityDomainException.NotFound("فایل تفاهم‌نامه بارگذاری نشده است.");
        return Ok(await ReadAsync(storage, company.AgreementFile, ct));
    }

    private async Task<CompanyDetailsDto> DetailsAsync(Company company, CancellationToken ct) =>
        company.ToDetails(await Db.SchemePlans.Where(p => p.SchemeId == company.SchemeId).ToListAsync(ct));

    private static void EnsurePlans(SchemeSettings settings, IReadOnlyList<int> planIds)
    {
        if (planIds.Any(id => !settings.Plans.Any(p => p.Id == id && p.IsActive)))
            throw new FacilityDomainException("طرح انتخاب‌شده در اطلاعات پایه فعال نیست.");
    }
}
