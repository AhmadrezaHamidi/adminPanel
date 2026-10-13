using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using FacilityService.Application.Common;

namespace FacilityService.Application.AdminPanel.Contracts.BasicInfo;

// ══ تب «اطلاعات پایه طرح» — US-A2 ══

/// <summary>طرح‌های کلان (نگین میثاق، شجره طیبه، هم‌پیمان، ...) — فیلد ۲۰۶. اول این انتخاب می‌شود.</summary>
public sealed record GetSchemesQuery : FacilityBaseQuery<FacilityBaseMessageResponse<IReadOnlyList<SchemeDto>>>;

public sealed record SchemeDto(int Id, string Code, string Title, bool IsActive);

public sealed record GetBasicInfoQuery(int SchemeId) : FacilityBaseQuery<FacilityBaseMessageResponse<BasicInfoDto>>;

/// <param name="UsableTable">جدول درصد قابل استفاده از میانگین: هر ردیف یک مدت، هر ستون یک نرخ.</param>
/// <remarks>نرخ‌ها و درصدها «درصد» هستند (۴ یعنی ۴٪)، مثل نمونهٔ پنل.</remarks>
public sealed record BasicInfoDto(
    int SchemeId,
    IReadOnlyList<ContractType> ContractTypes,
    decimal QardHasanRate,
    IReadOnlyList<decimal> MurabahaRates,
    IReadOnlyList<int> RepaymentTermsMonths,
    decimal SalaryFromSepahMultiplierYes,
    decimal SalaryFromSepahMultiplierNo,
    int ContractDurationMonths,
    int GraceMonthsAfterExpiry,
    int MaxPlansPerCompany,
    int PersonnelIntroductionDelayMonths,
    int WaitingPeriodDays,
    IReadOnlyList<UsablePercentDto> UsableTable,
    string RowVersion,
    bool DigitalApprovalEnabled = false);

public sealed record UsablePercentDto(int TermMonths, ContractType ContractType, decimal Rate, decimal UsablePercent);

/// <summary>ذخیرهٔ کامل تنظیمات طرح (دکمهٔ «ذخیرهٔ تنظیمات پایه»). پر کردن همهٔ موارد الزامی نیست (نکتهٔ سند).</summary>
public sealed record UpdateBasicInfoCommand : FacilityBaseCommand<FacilityBaseMessageResponse<BasicInfoDto>>
{
    [JsonIgnore, BindNever] public int SchemeId { get; init; }

    /// <summary>فیلد ۲۲: حداقل ۱، حداکثر ۲ (قرض‌الحسنه، مرابحه)</summary>
    [MinLength(1), MaxLength(2)] public IReadOnlyList<ContractType>? ContractTypes { get; init; }

    /// <summary>فیلد ۲۳۲: نرخ قرض‌الحسنه، ۰ تا ۴ درصد</summary>
    [Range(0, 4)] public decimal? QardHasanRate { get; init; }

    /// <summary>فیلد ۳۰: نرخ‌های مرابحه (درصد)، هرکدام ۰ تا ۲۳؛ نمونهٔ پنل ۵ نرخ. null = تغییر نکند</summary>
    [MaxLength(5)] public IReadOnlyList<decimal>? MurabahaRates { get; init; }

    /// <summary>فیلد ۱۹۶: مدت‌های بازپرداخت، مضرب ۳ از ۳ تا ۶۰ ماه</summary>
    [MaxLength(20)] public IReadOnlyList<int>? RepaymentTermsMonths { get; init; }

    /// <summary>فیلد ۲۳۰: ضریب حقوق از سپه (بله)، ۰٫۰۱ تا ۱۰ با دو رقم اعشار</summary>
    [Range(0.01, 10)] public decimal? SalaryFromSepahMultiplierYes { get; init; }

    [Range(0.01, 10)] public decimal? SalaryFromSepahMultiplierNo { get; init; }

    /// <summary>فیلد ۲۲۹: مدت قرارداد ۱ تا ۱۲۰ ماه</summary>
    [Range(1, 120)] public int? ContractDurationMonths { get; init; }

    /// <summary>مهلت استفاده از مانده اعتبار پس از انقضا (ماه) — نمونهٔ پنل</summary>
    [Range(0, 120)] public int? GraceMonthsAfterExpiry { get; init; }

    /// <summary>فیلد ۲۲۸: حداکثر تعداد طرح قابل انتخاب ۱ تا ۱۰</summary>
    [Range(1, 10)] public int? MaxPlansPerCompany { get; init; }

    /// <summary>مهلت مجاز شدن معرفی پرسنل پس از انعقاد قرارداد (ماه) — نمونهٔ پنل</summary>
    [Range(0, 120)] public int? PersonnelIntroductionDelayMonths { get; init; }

    /// <summary>فیلد ۲۲۷: دورهٔ انتظار معرفی به بانک ۰ تا ۱۸۰ روز</summary>
    [Range(0, 180)] public int? WaitingPeriodDays { get; init; }

    /// <summary>مرحلهٔ «تأیید شعبهٔ دیجیتال» بعد از تأیید اعتبارات ⚠ Q</summary>
    public bool? DigitalApprovalEnabled { get; init; }

    /// <summary>فیلد ۱۹۷: درصد قابل استفاده ۰٫۱ تا ۱۰۰ با دو رقم اعشار. هر ردیف یک طرح؛ ردیف حذف‌شده غیرفعال می‌شود. null = تغییر نکند</summary>
    public IReadOnlyList<UsablePercentDto>? UsableTable { get; init; }

    [Required] public string RowVersion { get; init; } = null!;
}

/// <summary>طرح‌های قابل انتخاب (ترکیب نوع عقد × نرخ × مدت) برای فرم شرکت و تخصیص وام.</summary>
public sealed record GetPlansQuery(int SchemeId) : FacilityBaseQuery<FacilityBaseMessageResponse<IReadOnlyList<PlanDto>>>;

public sealed record PlanDto(int Id, ContractType ContractType, decimal Rate, int TermMonths, decimal UsablePercent, string Title);

// ── فهرست‌های داینامیک (دلایل لغو، رد، عدم اعطای غیرحضوری، نوع مستند) ──

public sealed record GetReasonsQuery(ReasonType Type, bool IncludeInactive = false)
    : FacilityBaseQuery<FacilityBaseMessageResponse<IReadOnlyList<ReasonDto>>>;

public sealed record ReasonDto(int Id, ReasonType Type, string Title, bool IsActive, int SortOrder);

public sealed record CreateReasonCommand : FacilityBaseCommand<FacilityBaseMessageResponse<ReasonDto>>
{
    [Required] public ReasonType Type { get; init; }

    /// <summary>فیلد ۴۶: ۳ تا ۱۰۰ حرف فارسی</summary>
    [Required, StringLength(100, MinimumLength = 3)] public string Title { get; init; } = null!;
}

public sealed record UpdateReasonCommand : FacilityBaseCommand<FacilityBaseMessageResponse<ReasonDto>>
{
    [JsonIgnore, BindNever] public int Id { get; init; }
    [Required, StringLength(100, MinimumLength = 3)] public string Title { get; init; } = null!;
    public bool IsActive { get; init; } = true;
    [Range(0, 1000)] public int SortOrder { get; init; }
}

/// <summary>حذف نرم (غیرفعال)؛ رکوردهای قدیمی که این دلیل را دارند سالم می‌مانند.</summary>
public sealed record DeleteReasonCommand(int Id) : FacilityBaseCommand<FacilityBaseMessageResponse<bool>>;
