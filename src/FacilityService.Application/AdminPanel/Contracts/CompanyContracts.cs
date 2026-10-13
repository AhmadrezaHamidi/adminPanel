using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using FacilityService.Application.Common;

namespace FacilityService.Application.AdminPanel.Contracts.Companies;

// ══ تب «مدیریت شرکت‌ها» — US-B1..B6، US-A5 ══
// دامنه: کاربر شعبه فقط شرکت‌های شعبهٔ خود (BranchCode شرکت)، شرکت فقط خودش (Id)، ادمین/دیجیتال همه.

public sealed record SearchCompaniesQuery : FacilityPagedQuery<FacilityBaseMessageResponse<CompanySearchResultDto>>
{
    public CompanyStatus? Status { get; init; }

    /// <summary>فقط برای ادمین/دیجیتال معنی دارد؛ برای کاربر شعبه نادیده گرفته می‌شود (دامنه‌اش ثابت است).</summary>
    [StringLength(50)] public string? BranchCode { get; init; }
}

/// <param name="ActiveCount">سرتیتر نمونه: «X شرکت فعال از Y شرکت ثبت‌شده» (در دامنهٔ کاربر)</param>
public sealed record CompanySearchResultDto(FacilityPagedResponse<CompanyListItemDto> Page, int ActiveCount, int RegisteredCount);

public sealed record CompanyListItemDto(
    long Id, string Name, string NationalId, string AgreementNumber, DateOnly ContractDate,
    int PlanCount, RegistrarDto Registrar, CompanyStatus Status, string BranchCode);

public sealed record GetCompanyQuery(long Id) : FacilityBaseQuery<FacilityBaseMessageResponse<CompanyDetailsDto>>;

public sealed record CompanyDetailsDto(
    long Id, int SchemeId, string Name, string NationalId, string AgreementNumber, string AccountNumber,
    DateOnly ContractDate, DateOnly AccountOpeningDate, int AccountOpeningDayOfMonth, bool SalaryFromSepah,
    IReadOnlyList<PlanRefDto> Plans, StoredFileDto? AgreementFile,
    RegistrarDto Registrar, DateTime CreatedAt, CompanyStatus Status, CancellationInfoDto? Cancellation,
    string BranchCode, string RowVersion);

public sealed record PlanRefDto(int PlanId, string Title);

public sealed record CancellationInfoDto(DateOnly CancelDate, string Reason, string Description, StoredFileDto? File, RegistrarDto CancelledBy, DateTime CancelledAt);

/// <summary>US-B2 — ثبت شرکت. کد شعبهٔ شرکت = کد شعبهٔ کاربر ثبت‌کننده (ادمین می‌تواند BranchCode بدهد).</summary>
public record CreateCompanyCommand : FacilityBaseCommand<FacilityBaseMessageResponse<CompanyDetailsDto>>
{
    [Required, Range(1, int.MaxValue)] public int SchemeId { get; init; }

    /// <summary>فیلد ۲۱۷: ۳ تا ۱۰۰ حرف فارسی، فاصله و عدد</summary>
    [Required, StringLength(100, MinimumLength = 3)]
    [RegularExpression(@"^[؀-ۿ‌\s0-9۰-۹]+$", ErrorMessage = "نام شرکت فقط حروف فارسی، فاصله و عدد")]
    public string Name { get; init; } = null!;

    /// <summary>فیلد ۲۱۸: شناسهٔ ملی دقیقاً ۱۱ رقم</summary>
    [Required, RegularExpression(@"^\d{11}$", ErrorMessage = "شناسهٔ ملی ۱۱ رقم است")]
    public string NationalId { get; init; } = null!;

    /// <summary>فیلد ۲۱۹: شمارهٔ تفاهم‌نامه ۳ تا ۵۰؛ حرف، عدد، / - .</summary>
    [Required, StringLength(50, MinimumLength = 3), RegularExpression(@"^[\p{L}0-9/\-.]+$")]
    public string AgreementNumber { get; init; } = null!;

    /// <summary>فیلد ۲۲۰: شمارهٔ حساب جاری ۸ تا ۲۴ رقم</summary>
    [Required, RegularExpression(@"^\d{8,24}$")]
    public string AccountNumber { get; init; } = null!;

    /// <summary>فیلد ۲۲۱: تاریخ انعقاد قرارداد (شمسی ۱۴۰۰/۰۱/۰۱ تا ۱۴۵۰/۱۲/۲۹)</summary>
    [Required] public DateOnly ContractDate { get; init; }

    /// <summary>فیلد ۲۲۲: روز افتتاح حساب سپرده؛ روز ماهِ این تاریخ «روز مجاز انتقال اعتبار» است</summary>
    [Required] public DateOnly AccountOpeningDate { get; init; }

    /// <summary>فیلد ۲۳۱: دریافت حقوق پرسنل از بانک سپه</summary>
    public bool SalaryFromSepah { get; init; }

    /// <summary>طرح‌های مندرج در تفاهم‌نامه؛ حداقل ۱ و حداکثر سقف اطلاعات پایه</summary>
    // = new List — نه [] : آرایهٔ ثابت‌اندازه جلوی Model Binding فرم (multipart) را می‌گیرد و مقدار خالی می‌ماند.
    [Required, MinLength(1)] public IReadOnlyList<int> PlanIds { get; init; } = new List<int>();

    /// <summary>فقط ادمین/دیجیتال؛ برای کاربر شعبه از پروفایل خودش پر می‌شود.</summary>
    [StringLength(50)] public string? BranchCode { get; init; }

    /// <summary>فیلد ۲۲۳: فایل تفاهم‌نامه (pdf, jpg, jpeg, png, zip تا ۵ مگابایت). کنترلر از فرم پر می‌کند.</summary>
    [JsonIgnore, BindNever] public FileUpload? AgreementFile { get; init; }
}

/// <summary>ویرایش شرکت (نمونهٔ پنل). شناسهٔ ملی و شعبه قابل تغییر نیست.</summary>
public sealed record UpdateCompanyCommand : FacilityBaseCommand<FacilityBaseMessageResponse<CompanyDetailsDto>>
{
    [JsonIgnore, BindNever] public long Id { get; init; }

    [Required, StringLength(100, MinimumLength = 3)]
    [RegularExpression(@"^[؀-ۿ‌\s0-9۰-۹]+$")]
    public string Name { get; init; } = null!;

    [Required, StringLength(50, MinimumLength = 3), RegularExpression(@"^[\p{L}0-9/\-.]+$")]
    public string AgreementNumber { get; init; } = null!;

    [Required, RegularExpression(@"^\d{8,24}$")] public string AccountNumber { get; init; } = null!;
    [Required] public DateOnly ContractDate { get; init; }
    [Required] public DateOnly AccountOpeningDate { get; init; }
    public bool SalaryFromSepah { get; init; }
    // = new List — نه [] : آرایهٔ ثابت‌اندازه جلوی Model Binding فرم (multipart) را می‌گیرد و مقدار خالی می‌ماند.
    [Required, MinLength(1)] public IReadOnlyList<int> PlanIds { get; init; } = new List<int>();
    [JsonIgnore, BindNever] public FileUpload? AgreementFile { get; init; }
    [Required] public string RowVersion { get; init; } = null!;
}

/// <summary>حذف شرکت (نرم؛ در داشبورد «شرکت‌های حذف‌شده» می‌ماند). فقط وقتی درخواست تأییدشده ندارد.</summary>
public sealed record DeleteCompanyCommand : FacilityBaseCommand<FacilityBaseMessageResponse<bool>>
{
    [JsonIgnore, BindNever] public long Id { get; init; }
    [Required, StringLength(500, MinimumLength = 5)] public string Description { get; init; } = null!;
}

/// <summary>مدال لغو قرارداد (US-B6): تاریخ، دلیل از فهرست، توضیح و فایل نامه همه الزامی.</summary>
public sealed record CancelCompanyContractCommand : FacilityBaseCommand<FacilityBaseMessageResponse<CompanyDetailsDto>>
{
    [JsonIgnore, BindNever] public long Id { get; init; }

    /// <summary>فیلد ۲۳۵: از ۱۴۰۵/۰۱/۰۱ تا امروز</summary>
    [Required] public DateOnly CancelDate { get; init; }

    /// <summary>فیلد ۲۳۶: از «دلایل لغو قرارداد» اطلاعات پایه</summary>
    [Required, Range(1, int.MaxValue)] public int ReasonId { get; init; }

    /// <summary>فیلد ۲۳۷: ۵ تا ۱۰۰۰ حرف</summary>
    [Required, StringLength(1000, MinimumLength = 5)] public string Description { get; init; } = null!;

    /// <summary>فایل نامهٔ لغو (pdf, jpg, jpeg, png تا ۵ مگابایت) — الزامی</summary>
    [JsonIgnore, BindNever] public FileUpload? LetterFile { get; init; }
}

/// <summary>Dropdown «انتخاب شرکت» در همهٔ تب‌ها؛ فقط شرکت‌های دامنهٔ کاربر (فیلد ۲۲۴ و ۲۵۰).</summary>
public sealed record GetCompanyLookupQuery([property: StringLength(50)] string? Term, bool ActiveOnly = true)
    : FacilityBaseQuery<FacilityBaseMessageResponse<IReadOnlyList<FacilityLookupItemDto>>>;

// ── میانگین موجودی حساب جاری (US-B4) و مستندات (US-B5) ──

public sealed record GetCompanyBalancesQuery(long CompanyId) : FacilityBaseQuery<FacilityBaseMessageResponse<CompanyBalancesDto>>;

/// <param name="Months">ماه‌های سال جاری قرارداد</param>
public sealed record CompanyBalancesDto(long CompanyId, IReadOnlyList<MonthlyBalanceDto> Months, string RowVersion);

/// <param name="Month">ماه شمسی به‌صورت «۱۴۰۵/۰۷»</param>
/// <param name="RemainingCredit">مانده اعتبار تا این ماه (محاسبه‌شده از وام‌های تخصیص‌یافته)</param>
/// <param name="HasDocuments">false ← هینت «برای این میانگین مستندی پیوست نشده است»</param>
public sealed record MonthlyBalanceDto(string Month, long? AverageBalance, long? RemainingCredit, int DocumentCount, bool HasDocuments,
    RegistrarDto? LastEditedBy, DateTime? LastEditedAt);

/// <summary>ذخیرهٔ میانگین‌ها (فرانت قبلش تأیید می‌گیرد). مبلغ قبلی و جدید در گزارش تغییرات ثبت می‌شود.</summary>
public sealed record UpdateCompanyBalancesCommand : FacilityBaseCommand<FacilityBaseMessageResponse<CompanyBalancesDto>>
{
    [JsonIgnore, BindNever] public long CompanyId { get; init; }
    [Required, MinLength(1), MaxLength(24)] public IReadOnlyList<MonthlyBalanceInput> Months { get; init; } = [];
    [Required] public string RowVersion { get; init; } = null!;
}

public sealed record MonthlyBalanceInput
{
    [Required, RegularExpression(@"^\d{4}/\d{2}$")] public string Month { get; init; } = null!;

    /// <summary>فیلد ۲۲۵: ۱ ریال تا ۱۵ رقم؛ null یعنی خالی کردن</summary>
    [Range(1, 999_999_999_999_999)] public long? AverageBalance { get; init; }
}

public sealed record GetBalanceDocumentsQuery(long CompanyId, string? Month)
    : FacilityBaseQuery<FacilityBaseMessageResponse<IReadOnlyList<BalanceDocumentDto>>>;

public sealed record BalanceDocumentDto(long Id, string? Month, string DocumentType, string? Description, StoredFileDto File);

public sealed record UploadBalanceDocumentsCommand : FacilityBaseCommand<FacilityBaseMessageResponse<IReadOnlyList<BalanceDocumentDto>>>
{
    [JsonIgnore, BindNever] public long CompanyId { get; init; }
    [RegularExpression(@"^\d{4}/\d{2}$")] public string? Month { get; init; }

    /// <summary>فیلد ۲۶۱: نوع مستند از اطلاعات پایه (ReasonType.DocumentType)</summary>
    [Required, Range(1, int.MaxValue)] public int DocumentTypeId { get; init; }

    /// <summary>فیلد ۲۰۱: تا ۵۰۰ حرف</summary>
    [StringLength(500)] public string? Description { get; init; }

    /// <summary>یک یا چند فایل؛ pdf, doc, docx, xls, xlsx, zip, jpg, png تا ۵ مگابایت</summary>
    [JsonIgnore, BindNever] public IReadOnlyList<FileUpload> Files { get; init; } = [];
}

public sealed record DownloadBalanceDocumentQuery(long CompanyId, long DocumentId) : FacilityBaseQuery<FacilityBaseMessageResponse<FileUpload>>;

/// <summary>فقط ادمین (معیار پذیرش ۳).</summary>
public sealed record DeleteBalanceDocumentCommand(long CompanyId, long DocumentId) : FacilityBaseCommand<FacilityBaseMessageResponse<bool>>;

public sealed record DownloadAgreementFileQuery(long CompanyId) : FacilityBaseQuery<FacilityBaseMessageResponse<FileUpload>>;
