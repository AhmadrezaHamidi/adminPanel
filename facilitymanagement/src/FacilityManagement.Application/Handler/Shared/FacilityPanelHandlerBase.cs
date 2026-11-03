using System.Text.Json;
using FacilityManagement.Contracts.Services.Storage;
using FacilityManagement.Contracts.Transaction;
using FacilityManagement.Domain.Services.BasicInfo;
using FacilityManagement.Domain.Services.ChangeLogs;
using FacilityManagement.Domain.Services.Common;
using FacilityManagement.Domain.Services.Companies;
using FacilityManagement.Domain.Services.Employees;
using FacilityManagement.Domain.Services.Loans;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using static OmidBank.Common.Enums;

namespace FacilityManagement.Application.Handler.Shared;

/// <summary>
/// پایهٔ Handlerهای پنل: کاربر جاری، زمان، Repositoryها، بارگذاری منبع در دامنهٔ کاربر و گزارش تغییرات.
/// قاعدهٔ دامنه (معیار پذیرش ۴ و ۵): منبع خارج از دامنه «یافت نشد» برمی‌گرداند تا وجودش لو نرود.
/// هر Command فقط یک بار UnitOfWork.SaveChangesAsync می‌کند.
/// </summary>
public abstract class FacilityPanelHandlerBase
{
    private readonly FacilityHandlerServices _services;

    protected FacilityPanelHandlerBase(FacilityHandlerServices services)
    {
        _services = services;
    }

    protected ISchemeRepository SchemeRepository => _services.SchemeRepository;
    protected ICompanyRepository CompanyRepository => _services.CompanyRepository;
    protected IPersonnelRepository PersonnelRepository => _services.PersonnelRepository;
    protected ILoanRepository LoanRepository => _services.LoanRepository;
    protected IChangeLogRepository ChangeLogRepository => _services.ChangeLogRepository;
    protected IStoredFileRepository FileRepository => _services.FileRepository;
    protected IUnitOfWork UnitOfWork => _services.UnitOfWork;

    protected FacilityPanelUser User => _services.CurrentUser.Value;
    protected PanelPermissions Permissions => User.Permissions;
    protected Registrar Me => User.ToRegistrar();
    protected DateTime Now => _services.Time.GetUtcNow().UtcDateTime;
    protected DateOnly Today => FacilityClock.Today(_services.Time);

    protected static BaseMessageResponse<T> Ok<T>(T data, string message = "عملیات با موفقیت انجام شد.")
    {
        var response = MessageResponse.GenerateMessageResponse<T>(EResponseStatusCode.DoneSuccessfully, data);
        response.Message = message;
        return response;
    }

    protected static FacilityDomainException Invalid(string message) => new FacilityDomainException(message);

    /// <summary>
    /// ادمین سامانه: طبق ماتریس سند، فقط ادمین «اطلاعات پایهٔ طرح» را با دامنهٔ سراسری ویرایش می‌کند.
    /// برای قواعدی که سند مخصوص ادمین تعریف کرده (مثل US-A6: توضیح و فایل اجباری در تصمیم).
    /// </summary>
    protected bool IsSystemAdmin => Permissions.ScopeFor(FacilityPermissionKeys.BasicInfoEdit).All;

    // ── مجوز روی منبع ──

    protected bool CanOn(string key, CompanyEntity company) => Permissions.Can(key, Resource(company));

    protected static FacilityResource Resource(CompanyEntity c) => FacilityResource.OfCompany(c.BranchCode, c.Id.ToString());

    protected bool CanOnAny(CompanyEntity company, params string[] keys) => keys.Any(k => CanOn(k, company));

    /// <summary>اولین کلید ← 403 با پیام؛ برای عملیاتی که دیدن منبع مجاز است ولی تغییرش نه.</summary>
    protected void Require(string key, CompanyEntity company, string? message = null)
    {
        if (!CanOn(key, company)) throw FacilityDomainException.Forbidden(message ?? FacilityAccess.ForbiddenMessage);
    }

    protected IQueryable<CompanyEntity> CompaniesWithDetails() => CompanyRepository.CompaniesWithDetails;

    /// <summary>شرکت حذف‌نشده‌ای که حداقل یکی از کلیدها روی آن مجاز است؛ وگرنه 404.</summary>
    protected async Task<CompanyEntity> CompanyInScopeAsync(long id, CancellationToken ct, params string[] keys)
    {
        var company = await CompaniesWithDetails().FirstOrDefaultAsync(c => c.Id == id && c.DeletedAt == null, ct);
        if (company == null || !CanOnAny(company, keys)) throw FacilityDomainException.NotFound("شرکت یافت نشد.");
        return company;
    }

    /// <summary>فیلتر دامنهٔ یک کلید روی شرکت‌ها (قبل از صفحه‌بندی).</summary>
    protected IQueryable<CompanyEntity> ScopedCompanies(string key) =>
        Permissions.ScopeFor(key).Apply(CompanyRepository.Companies.Where(c => c.DeletedAt == null), c => c.BranchCode, c => c.Id.ToString());

    /// <summary>فیلتر دامنه روی درخواست‌های وام.</summary>
    protected IQueryable<LoanRequestEntity> ScopedLoans(string key) =>
        Permissions.ScopeFor(key).Apply(LoanRepository.Requests, l => l.BranchCode, l => l.CompanyId.ToString());

    /// <summary>
    /// لیست درخواست‌های قابل‌مشاهده (Q12 / قاعدهٔ فرایندی ۱): درخواست در مرحلهٔ مدیر شرکت فقط برای کسی دیده می‌شود
    /// که صف مدیر را می‌بیند یا خودش ثبت‌کنندهٔ مجاز آن شرکت است؛ کاربر شعبه از مرحلهٔ اعتبارات به بعد می‌بیند.
    /// </summary>
    protected IQueryable<LoanRequestEntity> ViewableLoans()
    {
        var managerStage = new[] { LoanRequestStatus.PendingManager, LoanRequestStatus.RejectedByManager };
        var early = ScopedLoans(FacilityPermissionKeys.ManagerApprovalView).Select(l => l.Id)
            .Union(ScopedLoans(FacilityPermissionKeys.LoansCreate).Select(l => l.Id));
        return ScopedLoans(FacilityPermissionKeys.LoansView)
            .Where(l => !managerStage.Contains(l.Status) || early.Contains(l.Id));
    }

    /// <summary>همان قاعدهٔ <see cref="ViewableLoans"/> برای یک درخواست مشخص.</summary>
    protected bool CanSeeStage(LoanRequestEntity l) =>
        (l.Status != LoanRequestStatus.PendingManager && l.Status != LoanRequestStatus.RejectedByManager)
        || CanOn(FacilityPermissionKeys.ManagerApprovalView, l) || CanOn(FacilityPermissionKeys.LoansCreate, l);

    // ── اطلاعات پایه ──

    protected async Task<SchemeSettingsEntity> SettingsAsync(int schemeId, CancellationToken ct) =>
        await SchemeRepository.GetSettingsAsync(schemeId, ct)
        ?? throw FacilityDomainException.NotFound("اطلاعات پایهٔ این طرح تعریف نشده است.");

    /// <summary>
    /// طرح پیش‌فرض، برای فراخوان‌هایی که طرح نمی‌فرستند. تا وقتی یک طرح فعال هست کار می‌کند؛
    /// با طرح دوم عمداً خطا می‌دهد تا کسی بی‌خبر فهرست طرح اشتباهی را نگیرد.
    /// </summary>
    protected async Task<int> DefaultSchemeIdAsync(CancellationToken ct)
    {
        var active = await SchemeRepository.Schemes.Where(s => s.IsActive).Select(s => s.Id).Take(2).ToListAsync(ct);
        if (active.Count == 1) return active[0];
        if (active.Count == 0) throw Invalid("هیچ طرح فعالی تعریف نشده است.");
        throw Invalid("بیش از یک طرح فعال وجود دارد؛ طرح را در درخواست مشخص کنید (schemeId).");
    }

    /// <summary>
    /// دلیل، در دامنهٔ طرح. هر دلیل به یک طرح تعلق دارد، پس دلیلی که به طرح این شرکت
    /// تعلق ندارد همان‌قدر نامعتبر است که دلیل ناموجود.
    /// </summary>
    protected async Task<ReasonEntity> ReasonAsync(int? id, ReasonType type, int schemeId, string requiredMessage, CancellationToken ct)
    {
        if (id is null or <= 0) throw Invalid(requiredMessage);
        return await SchemeRepository.Reasons.FirstOrDefaultAsync(r => r.Id == id && r.SchemeId == schemeId && r.Type == type && r.IsActive, ct)
               ?? throw Invalid(requiredMessage);
    }

    /// <summary>
    /// دلیل، بدون قید طرح — برای تصمیم گروهی که ردیف‌هایش می‌توانند از چند طرح باشند.
    /// تطابق طرح همان‌جا و برای هر ردیف بررسی می‌شود، تا ردیف ناهمخوان رد شود نه کل دسته.
    /// </summary>
    protected async Task<ReasonEntity> ReasonAnySchemeAsync(int? id, ReasonType type, string requiredMessage, CancellationToken ct)
    {
        if (id is null or <= 0) throw Invalid(requiredMessage);
        return await SchemeRepository.Reasons.FirstOrDefaultAsync(r => r.Id == id && r.Type == type && r.IsActive, ct)
               ?? throw Invalid(requiredMessage);
    }

    /// <summary>طرح‌های تفاهم‌نامهٔ شرکت به ترتیب ثبت.</summary>
    protected static IReadOnlyList<SchemePlanEntity> PlansOf(CompanyEntity company, SchemeSettingsEntity settings) =>
        company.Plans.Select(cp => settings.Plans.FirstOrDefault(p => p.Id == cp.PlanId)).Where(p => p != null).Cast<SchemePlanEntity>().ToList();

    /// <summary>درخواست‌های ردنشده/لغونشدهٔ شرکت با تاریخ مبنای ثبتشان (کسر از اعتبار).</summary>
    protected async Task<IReadOnlyList<Allocation>> AllocationsAsync(long companyId, CancellationToken ct) =>
        await LoanRepository.GetAllocationsAsync(companyId, ct);

    protected async Task<CompanyCredit> CreditAsync(CompanyEntity company, DateOnly baseDate, CancellationToken ct)
    {
        var settings = await SettingsAsync(company.SchemeId, ct);
        return CreditRules.Calculate(settings, company, PlansOf(company, settings), await AllocationsAsync(company.Id, ct), baseDate);
    }

    // ── فایل ──

    /// <summary>عمر لینک‌های دانلود (presigned URL).</summary>
    protected static readonly TimeSpan DownloadLinkLifetime = TimeSpan.FromMinutes(5);

    /// <summary>
    /// اعتبارسنجی (FileRules)، ذخیرهٔ محتوا از Stream همان IFormFile و افزودن متادیتا؛ متادیتا با SaveChanges همان Command ذخیره می‌شود.
    /// محتوا هیچ‌جا به byte[] تبدیل نمی‌شود.
    /// </summary>
    protected async Task<StoredFileEntity?> StoreAsync(IFacilityFileStorage storage, IFormFile? file, string[] extensions, long maxSize, bool required, CancellationToken ct)
    {
        var error = FileRules.Validate(file, extensions, maxSize, required);
        if (error != null) throw Invalid(error);
        if (file == null || file.Length == 0) return null;
        var name = Path.GetFileName(file.FileName);
        var contentType = string.IsNullOrEmpty(file.ContentType) ? "application/octet-stream" : file.ContentType;
        string key;
        await using (var content = file.OpenReadStream())
            key = await storage.PutAsync(name, contentType, content, file.Length, ct);
        var stored = new StoredFileEntity
        {
            FileName = name,
            ContentType = contentType,
            Size = file.Length,
            StorageKey = key,
            UploadedAt = Now,
            UploadedBy = Me.UserName,
        };
        FileRepository.Add(stored);
        return stored;
    }

    /// <summary>لینک موقت دانلود یک فایل ذخیره‌شده (بعد از بررسی مجوز در Handler).</summary>
    protected async Task<FileLinkDto> LinkAsync(IFacilityFileStorage storage, StoredFileEntity file, CancellationToken ct)
    {
        var url = await storage.GetDownloadUrlAsync(file.StorageKey, file.FileName, file.ContentType, DownloadLinkLifetime, ct)
                  ?? throw FacilityDomainException.NotFound("فایل یافت نشد.");
        return new FileLinkDto(url, file.FileName, file.ContentType, Now.Add(DownloadLinkLifetime));
    }

    /// <summary>
    /// خروجی ساخته‌شده (اکسل): در پوشهٔ exports ذخیره‌ساز گذاشته و لینک موقتش برگردانده می‌شود.
    /// این فایل‌ها ردیف جدول Files ندارند و با Lifecycle باکت پاک می‌شوند.
    /// </summary>
    protected async Task<FileLinkDto> ExportAsync(IFacilityFileStorage storage, string fileName, MemoryStream content, CancellationToken ct)
    {
        await using (content)
        {
            var key = await storage.PutAsync(fileName, Xlsx.ContentType, content, content.Length, ct, folder: "exports");
            var url = await storage.GetDownloadUrlAsync(key, fileName, Xlsx.ContentType, DownloadLinkLifetime, ct)
                      ?? throw new InvalidOperationException("لینک خروجی ساخته نشد.");
            return new FileLinkDto(url, fileName, Xlsx.ContentType, Now.Add(DownloadLinkLifetime));
        }
    }

    // ── گزارش تغییرات ──

    protected static readonly JsonSerializerOptions Json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    protected static string? ToJson(object? value) => value == null ? null : JsonSerializer.Serialize(value, Json);

    /// <summary>نام فرد برای متن جزئیات گزارش تغییرات.</summary>
    protected async Task<string> PersonnelNameAsync(long personnelId, CancellationToken ct) =>
        await PersonnelRepository.Personnel.Where(p => p.Id == personnelId).Select(p => p.FullName).FirstOrDefaultAsync(ct) ?? "—";

    protected ChangeLogEntity Log(ChangeLogCategory category, string action, string details, CompanyEntity? company,
        object? before = null, object? after = null, string? restoreKind = null, object? restorePayload = null)
    {
        var log = ChangeLogRules.Create(Now, Me, category, action, details, ToJson(before), ToJson(after), company,
            restoreKind, ToJson(restorePayload));
        ChangeLogRepository.Add(log);
        return log;
    }

    // ── درخواست‌های وام ──

    protected static FacilityResource Resource(LoanRequestEntity l) => FacilityResource.OfCompany(l.BranchCode, l.CompanyId.ToString());

    protected bool CanOn(string key, LoanRequestEntity l) => Permissions.Can(key, Resource(l));

    /// <summary>ردیف‌های جدول درخواست‌ها با نام شرکت، پرسنل، عنوان طرح و امکان لغو برای کاربر جاری.</summary>
    protected async Task<List<LoanRequestListItemDto>> LoanItemsAsync(IReadOnlyCollection<LoanRequestEntity> loans, CancellationToken ct)
    {
        if (loans.Count == 0) return new List<LoanRequestListItemDto>();
        var ids = loans.Select(l => l.Id).ToList();
        var companyIds = loans.Select(l => l.CompanyId).Distinct().ToList();
        var personnelIds = loans.Select(l => l.PersonnelId).Distinct().ToList();
        var planIds = loans.Select(l => l.PlanId).Distinct().ToList();
        var companies = await CompanyRepository.Companies.Where(c => companyIds.Contains(c.Id))
            .Select(c => new { c.Id, c.Name }).ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var people = await PersonnelRepository.Personnel.Where(p => personnelIds.Contains(p.Id))
            .Select(p => new { p.Id, p.FullName, p.PersonnelCode }).ToDictionaryAsync(p => p.Id, ct);
        var plans = await SchemeRepository.Plans.Where(p => planIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        // فرانت در هر ردیف خود فایل مستند مدیر شرکت را نشان می‌دهد، نه فقط تعدادش.
        var docs = (await LoanRepository.Requests.Where(l => ids.Contains(l.Id))
                .SelectMany(l => l.Documents.Select(d => new { RequestId = l.Id, d.File }))
                .ToListAsync(ct))
            .GroupBy(x => x.RequestId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<StoredFileDto>)g.Select(x => x.File.ToDto()).ToList());
        IReadOnlyList<StoredFileDto> none = Array.Empty<StoredFileDto>();
        return loans.Select(l =>
        {
            var hasPerson = people.TryGetValue(l.PersonnelId, out var p);
            var documents = docs.TryGetValue(l.Id, out var d) ? d : none;
            return new LoanRequestListItemDto(
                l.Id, l.BatchId, l.CompanyId, companies.TryGetValue(l.CompanyId, out var companyName) ? companyName : "—", l.BranchCode, l.PersonnelId,
                hasPerson ? p!.FullName : "—", hasPerson ? p!.PersonnelCode : "",
                plans.TryGetValue(l.PlanId, out var plan) ? plan.Title : "", l.Amount, l.PaymentOrder, l.CreatedAt, l.DecidedAt,
                l.Status, l.PostStage, l.Description, documents.Count,
                (l.Status == LoanRequestStatus.PendingManager || l.Status == LoanRequestStatus.PendingCredit) && CanOn(FacilityPermissionKeys.LoansCancel, l),
                documents);
        }).ToList();
    }

    protected static FacilityPagedResponse<T> Page<T>(IReadOnlyList<T> items, int total, int page, int pageSize) =>
        new FacilityPagedResponse<T>(items, total, page, pageSize);

    protected static (int Page, int Size) Paging(int page, int size, int defaultSize = 20, int max = 500) =>
        (Math.Max(1, page), size < 1 ? defaultSize : Math.Min(size, max));
}
