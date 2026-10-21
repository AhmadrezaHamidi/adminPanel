using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.Handler.Dashboard.Queries.ExportDashboard;

public sealed record ExportDashboardQuery(DashboardExport Report) : BaseQuery<BaseMessageResponse<FileLinkDto>>;
