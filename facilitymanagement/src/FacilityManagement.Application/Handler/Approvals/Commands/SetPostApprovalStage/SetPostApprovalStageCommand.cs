using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Approvals.Commands.SetPostApprovalStage;

/// <summary>تغییر «مرحلهٔ پس از تأیید» برای درخواست تأییدشده (نمونهٔ پنل). برای «عدم اعطای غیرحضوری» دلیل الزامی است.</summary>
public sealed record SetPostApprovalStageCommand : BaseCommand<BaseMessageResponse<LoanRequestListItemDto>>
{
    [JsonIgnore, BindNever] public long RequestId { get; init; }
    [Required] public PostApprovalStage Stage { get; init; }

    /// <summary>از «دلایل عدم اعطای تسهیلات غیرحضوری»</summary>
    public int? ReasonId { get; init; }

    [StringLength(1000)] public string? Description { get; init; }
}
