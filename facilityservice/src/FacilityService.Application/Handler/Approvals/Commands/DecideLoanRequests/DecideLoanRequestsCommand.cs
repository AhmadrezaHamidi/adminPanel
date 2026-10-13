using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using FacilityService.Contracts.Common;
using FacilityService.Contracts.Persistence;
using MediatR;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.Handler.Approvals.Commands.DecideLoanRequests;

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
