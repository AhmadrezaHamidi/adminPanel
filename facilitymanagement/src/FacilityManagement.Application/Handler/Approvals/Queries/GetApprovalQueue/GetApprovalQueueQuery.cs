using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Approvals.Queries.GetApprovalQueue;

/// <summary>صف هر مرحله. CompanyId اختیاری (فیلتر «همهٔ شرکت‌ها» فیلد ۲۵۰)؛ دامنهٔ کاربر همیشه اعمال می‌شود.</summary>
public sealed record GetApprovalQueueQuery : FacilityPagedQuery<BaseMessageResponse<FacilityPagedResponse<LoanRequestListItemDto>>>
{
    [JsonIgnore, BindNever] public ApprovalStage Stage { get; init; }
    public long? CompanyId { get; init; }

    /// <summary>null = فقط منتظر تصمیم؛ برای دیدن سابقه (تأییدشده/ردشده) وضعیت را بده.</summary>
    public LoanRequestStatus? Status { get; init; }
}
