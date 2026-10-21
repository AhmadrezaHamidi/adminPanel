using FacilityService.Api.Base;
using FacilityService.Api.Attributes;
using FacilityService.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Api.Controllers.V2.ChangeLogs;

/// <summary>تب «گزارش تغییرات». دستهٔ «کاربران» از Identity: GET UserManagement/SecurityAudit.</summary>
[Route("ChangeLogs")]
[ApiVersion("2")]
[SwaggerTag("گزارش تغییرات")]
public class ChangeLogsController(ILogger<ChangeLogsController> logger) : FacilityPanelControllerBase(logger)
{
    [HttpGet]
    [RequireFacilityPermission(K.AuditView)]
    [SwaggerOperation(OperationId = "ChangeLogs_Search", Summary = "لاگ عملیات", Description = "فیلتر دسته (1 شرکت، 2 پرسنل، 3 وام، 4 کاربران، 5 اطلاعات پایه؛ عنوان‌ها در Lookups/Enums)، شرکت، کاربر، تاریخ، متن؛ در دامنهٔ کاربر. همهٔ فرایندها (ثبت/ویرایش/حذف/لغو/تصمیم/بارگذاری فایل) لاگ می‌شوند.")]
    [SwaggerResponse(200, null, typeof(FacilityBaseMessageResponse<FacilityPagedResponse<ChangeLogItemDto>>))]
    public async Task<IActionResult> Search([FromQuery] SearchChangeLogsQuery query, CancellationToken ct) => HandleResult(await _mediator.Send(query, ct));

    [HttpGet("Users")]
    [RequireFacilityPermission(K.AuditView)]
    [SwaggerOperation(OperationId = "ChangeLogs_Users", Summary = "کاربران دارای ردیف در گزارش (برای سلکت فیلتر)",
        Description = "فقط کاربرانی که ردیف‌هایشان در دامنهٔ کاربر جاری دیده می‌شود؛ panelUserId همان چیزی است که به فیلتر داده می‌شود.")]
    [SwaggerResponse(200, null, typeof(FacilityBaseMessageResponse<IReadOnlyList<RegistrarDto>>))]
    public async Task<IActionResult> Users(CancellationToken ct) => HandleResult(await _mediator.Send(new GetChangeLogUsersQuery(), ct));

    [HttpGet("Export")]
    [RequireFacilityPermission(K.AuditExport)]
    [SwaggerOperation(OperationId = "ChangeLogs_Export", Summary = "خروجی اکسل گزارش (xlsx)",
        Description = "فیلترها دقیقاً همان فیلترهای لیست‌اند (شامل جستجوی متنی و فیلتر کاربر). پاسخ لینک موقت فایل xlsx است.")]
    [SwaggerResponse(200, "لینک موقت دانلود (۵ دقیقه)", typeof(FacilityBaseMessageResponse<FileLinkDto>))]
    public async Task<IActionResult> Export([FromQuery] ExportChangeLogsQuery query, CancellationToken ct) => HandleResult(await _mediator.Send(query, ct));

    [HttpPost("{id:long}/Restore")]
    [RequireFacilityPermission(K.AuditRestore)]
    [SwaggerOperation(OperationId = "ChangeLogs_Restore", Summary = "بازگردانی عملیات (US-A4)", Description = "فقط ادمین، فقط یک بار برای هر ردیف (canRestore در فهرست). قابل بازگردانی: ویرایش شرکت، حذف شرکت، میانگین موجودی، حذف مستند، "
                    + "ویرایش پرسنل، حذف پرسنل، اطلاعات پایه/طرح. تصمیم‌های تأیید/رد، عملیات وام و لغو قرارداد بازگردانی ندارند. "
                    + "اگر رکورد بعد از آن تغییر دوباره ویرایش شده باشد (یا بعد از تغییر میانگین وامی ثبت شده باشد) با 400 و پیام روشن رد می‌شود. توضیح الزامی.")]
    [SwaggerResponse(400, "قابل بازگردانی نیست یا تعارض دارد", typeof(FacilityBaseMessageResponse<object>))]
    [SwaggerResponse(200, null, typeof(FacilityBaseMessageResponse<ChangeLogItemDto>))]
    public async Task<IActionResult> Restore(long id, [FromBody] RestoreChangeCommand command, CancellationToken ct)
        => HandleResult(await _mediator.Send(command with { Id = id }, ct));
}
