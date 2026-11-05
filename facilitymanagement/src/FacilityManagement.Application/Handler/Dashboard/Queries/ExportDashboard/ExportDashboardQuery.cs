using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Dashboard.Queries.ExportDashboard;

public sealed record ExportDashboardQuery(DashboardExport Report) : BaseQuery<BaseMessageResponse<FileContentDto>>;
