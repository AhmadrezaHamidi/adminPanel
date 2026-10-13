using FacilityPanel.Api.Attributes;
using FacilityService.Application.AdminPanel.Contracts;
using FacilityService.Application.AdminPanel.Contracts.ChangeLogs;
using FacilityService.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityPanel.Api.Controllers;

/// <summary>تب «گزارش تغییرات». دستهٔ «کاربران» از Identity: GET UserManagement/SecurityAudit.</summary>
[Route("ChangeLogs")]
[ApiVersion("2")]
[SwaggerTag("گزارش تغییرات")]
public class ChangeLogsController(ILogger<ChangeLogsController> logger) : FacilityPanelControllerBase(logger)
{
    [HttpGet]
    [RequireFacilityPermission(K.AuditView)]
    [SwaggerOperation(OperationId = "ChangeLogs_Search", Summary = "لاگ عملیات", Description = "فیلتر نوع (شرکت/پرسنل/وام)، شرکت، کاربر، تاریخ؛ در دامنهٔ کاربر.")]
    [SwaggerResponse(200, null, typeof(FacilityBaseMessageResponse<FacilityPagedResponse<ChangeLogItemDto>>))]
    public async Task<IActionResult> Search([FromQuery] SearchChangeLogsQuery query, CancellationToken ct) => HandleResult(await _mediator.Send(query, ct));

    [HttpGet("Export")]
    [RequireFacilityPermission(K.AuditExport)]
    [SwaggerOperation(OperationId = "ChangeLogs_Export", Summary = "خروجی اکسل گزارش")]
    public async Task<IActionResult> Export([FromQuery] ExportChangeLogsQuery query, CancellationToken ct) => FileResult(await _mediator.Send(query, ct));

    [HttpPost("{id:long}/Restore")]
    [RequireFacilityPermission(K.AuditRestore)]
    [SwaggerOperation(OperationId = "ChangeLogs_Restore", Summary = "بازگردانی عملیات (US-A4)", Description = "فقط ادمین. ⚠ Q16: عملیات قابل بازگردانی تعیین شود.")]
    [SwaggerResponse(200, null, typeof(FacilityBaseMessageResponse<ChangeLogItemDto>))]
    public async Task<IActionResult> Restore(long id, [FromBody] RestoreChangeCommand command, CancellationToken ct)
        => HandleResult(await _mediator.Send(command with { Id = id }, ct));
}
