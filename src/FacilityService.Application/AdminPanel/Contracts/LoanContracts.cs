using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using FacilityService.Application.Common;

namespace FacilityService.Application.AdminPanel.Contracts.Loans;

// ══ تب «تخصیص وام» — US-E4, E5, D2..D6 ══
// هر درخواست به‌ازای یک نفر است؛ یک «ثبت» (Batch) چند درخواست هم‌طرح را با هم می‌سازد.
// جریان: ثبت ← در انتظار تأیید مدیر شرکت ← (تأیید) ← در انتظار تأیید اعتبارات ← [تأیید شعبهٔ دیجیتال اگر فعال است] ← تأییدشده ← مرحلهٔ پس از تأیید

public enum LoanRequestStatus : byte
{
    PendingManager = 1,
    RejectedByManager = 2,
    PendingCredit = 3,
    RejectedByCredit = 4,
    PendingDigital = 5,
    RejectedByDigital = 6,
    Approved = 7,
    Cancelled = 8,
}

/// <summary>مرحلهٔ پس از تأیید (نمونهٔ پنل؛ در سند نیست ⚠ Q17).</summary>
public enum PostApprovalStage : byte
{
    FileOpenedAtBranch = 1,      // تشکیل پرونده در شعبه
    ReceivedFromOmidBank = 2,    // دریافت تسهیلات از امید بانک
    ReceivedAtBranch = 3,        // دریافت تسهیلات در شعبه
    RemoteGrantDenied = 4,       // عدم اعطای تسهیلات غیرحضوری (دلیل الزامی)
}

public enum AllocationMode : byte
{
    /// <summary>مبلغ یکسان برای همه (فیلد ۱۵۱: single)</summary>
    Single = 1,
    /// <summary>مبلغ جدا برای هر نفر (variable)</summary>
    Variable = 2,
}

public enum EligibilityStatus : byte
{
    /// <summary>هنوز به مهلت معرفی پرسنل نرسیده</summary>
    IntroductionNotYetAllowed = 1,
    /// <summary>امروز روز مجاز انتقال اعتبار نیست (روز افتتاح حساب)</summary>
    NotTransferDay = 2,
    /// <summary>شرکت مجاز به ثبت درخواست وام در این ماه است</summary>
    Allowed = 3,
    /// <summary>قرارداد لغو یا منقضی شده</summary>
    ContractInactive = 4,
}

/// <summary>اعتبار و بنر وضعیت شرکت (US-E4، D2). BaseDate پیش‌فرض امروز.</summary>
public sealed record GetCompanyCreditQuery(long CompanyId, DateOnly? BaseDate)
    : FacilityBaseQuery<FacilityBaseMessageResponse<CompanyCreditDto>>;

/// <param name="Banner">بنر رنگی بالای تب</param>
/// <param name="TotalAverageBase">مجموع میانگین مبنای محاسبهٔ اعتبار (آخرین میانگین‌های مثبت)</param>
public sealed record CompanyCreditDto(
    long CompanyId, DateOnly BaseDate, EligibilityBannerDto Banner,
    long MonthRemainingCredit, long TotalAverageBase, long? CurrentMonthAverage,
    IReadOnlyList<PlanCreditDto> Plans);

public sealed record EligibilityBannerDto(EligibilityStatus Status, string Message, int? AllowedDayOfMonth);

/// <summary>ستون‌های جدول نمونه: نوع تسهیلات، نرخ، مدت، سهم از میانگین، درصد قابل‌استفاده، اعتبار ایجادشده، تخصیص‌یافته، مانده.</summary>
public sealed record PlanCreditDto(
    int PlanId, string Title, string ContractType, decimal Rate, int TermMonths,
    long ShareOfAverage, decimal UsablePercent, long CreatedCredit, long Allocated, long RemainingThisMonth);

/// <summary>
/// پیش‌نمایش و اعتبارسنجی زندهٔ فرم (هینت‌ها): مجموع، مجاز بودن، «حداکثر تا N نفر با این مبلغ».
/// فرانت هم محاسبه می‌کند؛ این Endpoint همان قواعد سرور را برمی‌گرداند تا ناهماهنگ نشوند.
/// </summary>
public sealed record PreviewLoanRequestQuery : FacilityBaseQuery<FacilityBaseMessageResponse<LoanRequestPreviewDto>>
{
    [JsonIgnore, BindNever] public long CompanyId { get; init; }
    [Required, Range(1, int.MaxValue)] public int PlanId { get; init; }
    public DateOnly? BaseDate { get; init; }
    [Required] public AllocationMode Mode { get; init; }
    [Range(0, 4_000_000_000)] public long? Amount { get; init; }
    public IReadOnlyList<LoanRequestItemInput> Items { get; init; } = [];
}

/// <param name="Messages">پیام‌های هینت به ترتیب نمایش (سبز/قرمز/راهنما)</param>
public sealed record LoanRequestPreviewDto(
    int SelectedCount, long Total, long RemainingCredit, bool IsAllowed, int? MaxCoverablePeople,
    long? SuggestedMaxAmount, IReadOnlyList<HintDto> Messages);

public enum HintLevel : byte { Info = 1, Success = 2, Warning = 3, Error = 4 }

public sealed record HintDto(HintLevel Level, string Text);

/// <summary>ثبت درخواست تخصیص وام برای پرسنل انتخاب‌شده (US-D3). مجموع نباید از مانده اعتبار طرح بیشتر شود.</summary>
public sealed record CreateLoanRequestsCommand : FacilityBaseCommand<FacilityBaseMessageResponse<LoanBatchDto>>
{
    [JsonIgnore, BindNever] public long CompanyId { get; init; }

    /// <summary>فیلد ۱۴۳: از طرح‌های مصوب تفاهم‌نامهٔ شرکت</summary>
    [Required, Range(1, int.MaxValue)] public int PlanId { get; init; }

    /// <summary>فیلد ۱۴۷: فقط در بازهٔ یک ماه گذشته بر اساس روز افتتاح حساب (قاعدهٔ ۹)</summary>
    [Required] public DateOnly BaseDate { get; init; }

    [Required] public AllocationMode Mode { get; init; }

    /// <summary>فیلد ۲۴۹: در حالت یکسان؛ ۱۰٬۰۰۰٬۰۰۰ تا ۴٬۰۰۰٬۰۰۰٬۰۰۰ ریال</summary>
    [Range(10_000_000, 4_000_000_000)] public long? Amount { get; init; }

    /// <summary>حداقل ۱ نفر؛ فقط پرسنل تأییدشده</summary>
    [Required, MinLength(1), MaxLength(1000)] public IReadOnlyList<LoanRequestItemInput> Items { get; init; } = [];

    [StringLength(1000)] public string? Description { get; init; }
}

public sealed record LoanRequestItemInput
{
    [Required, Range(1, long.MaxValue)] public long PersonnelId { get; init; }

    /// <summary>فیلد ۱۵۹: در حالت متغیر الزامی؛ ۱۰٬۰۰۰٬۰۰۰ تا ۴٬۰۰۰٬۰۰۰٬۰۰۰ ریال</summary>
    [Range(10_000_000, 4_000_000_000)] public long? Amount { get; init; }

    /// <summary>فیلد ۱۶۱: ترتیب پرداخت ۱ تا ۹۹۹۹ (پیش‌فرض اولویت پرسنل)</summary>
    [Range(1, 9_999)] public int? PaymentOrder { get; init; }
}

public sealed record LoanBatchDto(long BatchId, long CompanyId, int PlanId, AllocationMode Mode, long Total, IReadOnlyList<LoanRequestListItemDto> Requests);

public sealed record SearchLoanRequestsQuery : FacilityPagedQuery<FacilityBaseMessageResponse<FacilityPagedResponse<LoanRequestListItemDto>>>
{
    /// <summary>«درخواست‌های وام این شرکت» در تب تخصیص وام</summary>
    public long? CompanyId { get; init; }
    [StringLength(50)] public string? BranchCode { get; init; }
    public LoanRequestStatus? Status { get; init; }
    public int? PlanId { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
}

public sealed record LoanRequestListItemDto(
    long Id, long BatchId, long CompanyId, string CompanyName, string BranchCode, long PersonnelId, string PersonnelName, string PersonnelCode,
    string PlanTitle, long Amount, int PaymentOrder, DateTime CreatedAt, DateTime? DecidedAt,
    LoanRequestStatus Status, PostApprovalStage? PostStage, string? Description, int DocumentCount, bool CanCancel);

public sealed record GetLoanRequestQuery(long Id) : FacilityBaseQuery<FacilityBaseMessageResponse<LoanRequestDetailsDto>>;

public sealed record LoanRequestDetailsDto(
    LoanRequestListItemDto Summary, RegistrarDto Registrar, IReadOnlyList<LoanRequestHistoryDto> History, IReadOnlyList<StoredFileDto> Documents);

/// <summary>قاعدهٔ فرایندی ۵: تاریخ تصمیم، تصمیم‌گیرنده، وضعیت قبلی و جدید.</summary>
public sealed record LoanRequestHistoryDto(LoanRequestStatus? From, LoanRequestStatus To, PostApprovalStage? Stage,
    string? Reason, string? Description, RegistrarDto By, DateTime At);

/// <summary>US-D4: افزودن فرد به یک ثبت (قبل از تأیید اعتبارات).</summary>
public sealed record AddLoanBatchMemberCommand : FacilityBaseCommand<FacilityBaseMessageResponse<LoanBatchDto>>
{
    [JsonIgnore, BindNever] public long BatchId { get; init; }
    [Required] public LoanRequestItemInput Item { get; init; } = null!;
}

/// <summary>US-D4: حذف فرد از ثبت (قبل از هر تصمیم) — درخواست او لغو می‌شود.</summary>
public sealed record RemoveLoanBatchMemberCommand(long BatchId, long RequestId) : FacilityBaseCommand<FacilityBaseMessageResponse<LoanBatchDto>>;

/// <summary>US-D5: لغو درخواست یک نفر تا قبل از تأیید اعتبارات؛ دلیل از فهرست (قاعدهٔ ۸) + توضیح.</summary>
public sealed record CancelLoanRequestCommand : FacilityBaseCommand<FacilityBaseMessageResponse<LoanRequestListItemDto>>
{
    [JsonIgnore, BindNever] public long Id { get; init; }
    [Required, Range(1, int.MaxValue)] public int ReasonId { get; init; }
    [Required, StringLength(1000, MinimumLength = 5)] public string Description { get; init; } = null!;
}
