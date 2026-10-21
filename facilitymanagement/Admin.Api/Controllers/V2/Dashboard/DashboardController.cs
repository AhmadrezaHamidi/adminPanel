using Swashbuckle.AspNetCore.Annotations;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace Admin.Api.Controllers.V2.Dashboard;

/// <summary>تب «داشبورد مدیریتی».</summary>
[Route("Dashboard")]
[ApiVersion("2")]
[SwaggerTag("داشبورد مدیریتی")]
public class DashboardController : BaseFacilityAdminApi
{
    [HttpGet]
    [RequireFacilityPermission(K.DashboardView)]
    [SwaggerOperation(OperationId = "Dashboard_Get", Summary = "KPIها و نمودارها",
        Description = "۴ KPI، وضعیت درخواست‌ها، سهم طرح‌ها، اعتبار در برابر تخصیص، تفاهم‌نامه‌ها به تفکیک ماه، عملکرد ماهانه، شرکت‌های حذف‌شده. همه در دامنهٔ کاربر.")]
    [SwaggerResponse(200, null, typeof(BaseMessageResponse<DashboardDto>))]
    public async Task<IActionResult> Get([FromQuery] GetDashboardQuery query, CancellationToken ct) => BaseResult(await _mediator.Send(query, ct));

    [HttpGet("CompanyRanking")]
    [RequireFacilityPermission(K.DashboardView)]
    [SwaggerOperation(OperationId = "Dashboard_Ranking", Summary = "رتبه‌بندی شرکت‌ها", Description = "ماه خالی = تجمعی.")]
    [SwaggerResponse(200, null, typeof(BaseMessageResponse<IReadOnlyList<CompanyRankingDto>>))]
    public async Task<IActionResult> Ranking([FromQuery] GetCompanyRankingQuery query, CancellationToken ct) => BaseResult(await _mediator.Send(query, ct));

    [HttpGet("Months")]
    [RequireFacilityPermission(K.DashboardView)]
    [SwaggerOperation(OperationId = "Dashboard_Months", Summary = "ماه‌های دارای داده (برای فیلتر ماه و ترتیب ستون‌ها)",
        Description = "کلید ماه همیشه قالب 1404/05 دارد؛ همین کلید را به CompanyRanking?month= بدهید. ترتیب: تازه‌ترین اول.")]
    [SwaggerResponse(200, null, typeof(BaseMessageResponse<IReadOnlyList<MonthOptionDto>>))]
    public async Task<IActionResult> Months(CancellationToken ct) => BaseResult(await _mediator.Send(new GetDashboardMonthsQuery(), ct));

    [HttpGet("Exports/{report}")]
    [RequireFacilityPermission(K.DashboardExport)]
    [SwaggerOperation(OperationId = "Dashboard_Export", Summary = "خروجی اکسل xlsx (۵ دکمه)",
        Description = "report: 1 Companies (شرکت‌ها)، 2 Personnel (پرسنل)، 3 LoanRequests (درخواست‌ها)، 4 MonthlyAverages (میانگین‌ها)، 5 RemovedCompanies (شرکت‌های حذف‌شده) — "
                    + "عنوان‌ها در Lookups/Enums هم هست. فقط دادهٔ دامنهٔ کاربر. پاسخ لینک موقت فایل xlsx است.")]
    [SwaggerResponse(200, "لینک موقت دانلود (۵ دقیقه)", typeof(BaseMessageResponse<FileLinkDto>))]
    public async Task<IActionResult> Export(DashboardExport report, CancellationToken ct) => BaseResult(await _mediator.Send(new ExportDashboardQuery(report), ct));
}
