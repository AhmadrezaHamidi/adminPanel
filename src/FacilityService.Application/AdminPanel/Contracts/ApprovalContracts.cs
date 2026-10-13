using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using FacilityService.Application.AdminPanel.Contracts.Loans;
using FacilityService.Application.Common;

namespace FacilityService.Application.AdminPanel.Contracts.Approvals;

// ══ تب‌های «تأیید مدیر شرکت»، «تأیید اعتبارات» و مرحلهٔ «تأیید شعبهٔ دیجیتال» ══
// همهٔ تصمیم‌های گروهی در یک تراکنش (قاعدهٔ ۳)؛ رد گروهی: یک دلیل و توضیح برای همه (قاعدهٔ ۷).

/// <summary>صف هر مرحله. CompanyId اختیاری (فیلتر «همهٔ شرکت‌ها» فیلد ۲۵۰)؛ دامنهٔ کاربر همیشه اعمال می‌شود.</summary>
public sealed record GetApprovalQueueQuery : FacilityPagedQuery<FacilityBaseMessageResponse<FacilityPagedResponse<LoanRequestListItemDto>>>
{
    [JsonIgnore, BindNever] public ApprovalStage Stage { get; init; }
    public long? CompanyId { get; init; }

    /// <summary>null = فقط منتظر تصمیم؛ برای دیدن سابقه (تأییدشده/ردشده) وضعیت را بده.</summary>
    public LoanRequestStatus? Status { get; init; }
}

/// <summary>تأیید/رد تکی یا گروهی در یک مرحله.</summary>
public sealed record DecideLoanRequestsCommand : FacilityBaseCommand<FacilityBaseMessageResponse<DecisionResultDto>>
{
    [JsonIgnore, BindNever] public ApprovalStage Stage { get; init; }

    /// <summary>فیلد ۱۷۴: انتخاب تکی یا همگانی</summary>
    // = new List — نه [] : آرایهٔ ثابت‌اندازه جلوی Model Binding فرم (multipart) را می‌گیرد و مقدار خالی می‌ماند.
    [Required, MinLength(1), MaxLength(500)] public IReadOnlyList<long> RequestIds { get; init; } = new List<long>();

    [Required] public DecisionType Decision { get; init; }

    /// <summary>فیلد ۱۷۸: در رد الزامی؛ از «دلایل رد درخواست وام»</summary>
    public int? ReasonId { get; init; }

    /// <summary>فیلد ۲۵۱: تا ۱۰۰۰ حرف؛ در رد الزامی</summary>
    [StringLength(1000)] public string? Description { get; init; }

    /// <summary>پیوست سند/مصوبهٔ تصمیم (pdf, jpg, jpeg, png تا ۵ مگابایت)؛ اختیاری</summary>
    [JsonIgnore, BindNever] public FileUpload? Attachment { get; init; }
}

/// <param name="Skipped">درخواست‌هایی که در این مرحله نبودند یا خارج از دامنهٔ کاربر بودند (با دلیل)</param>
public sealed record DecisionResultDto(int Processed, IReadOnlyList<SkippedRequestDto> Skipped);

public sealed record SkippedRequestDto(long RequestId, string Reason);

/// <summary>تغییر «مرحلهٔ پس از تأیید» برای درخواست تأییدشده (نمونهٔ پنل). برای «عدم اعطای غیرحضوری» دلیل الزامی است.</summary>
public sealed record SetPostApprovalStageCommand : FacilityBaseCommand<FacilityBaseMessageResponse<LoanRequestListItemDto>>
{
    [JsonIgnore, BindNever] public long RequestId { get; init; }
    [Required] public PostApprovalStage Stage { get; init; }

    /// <summary>از «دلایل عدم اعطای تسهیلات غیرحضوری»</summary>
    public int? ReasonId { get; init; }

    [StringLength(1000)] public string? Description { get; init; }
}

/// <summary>شمارهٔ روی تب‌ها (قاعدهٔ ۱: «تعداد درخواست‌های در انتظار روی تب»). فقط مراحلی که کاربر مجوز دیدنشان را دارد.</summary>
public sealed record GetPendingCountsQuery : FacilityBaseQuery<FacilityBaseMessageResponse<PendingCountsDto>>;

public sealed record PendingCountsDto(int? PersonnelApproval, int? ManagerApproval, int? CreditApproval, int? DigitalApproval);
