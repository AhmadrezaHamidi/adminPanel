using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Loans.Queries.SearchLoanRequests;

public sealed record SearchLoanRequestsQuery : FacilityPagedQuery<BaseMessageResponse<FacilityPagedResponse<LoanRequestListItemDto>>>
{
    /// <summary>«درخواست‌های وام این شرکت» در تب تخصیص وام</summary>
    public long? CompanyId { get; init; }
    [StringLength(50)] public string? BranchCode { get; init; }
    public LoanRequestStatus? Status { get; init; }
    public int? PlanId { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
}
