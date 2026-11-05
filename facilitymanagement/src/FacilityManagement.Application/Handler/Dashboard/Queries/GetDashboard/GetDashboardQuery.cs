using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Dashboard.Queries.GetDashboard;

public sealed record GetDashboardQuery : BaseQuery<BaseMessageResponse<DashboardDto>>
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public long? CompanyId { get; init; }
    [StringLength(50)] public string? BranchCode { get; init; }
}
