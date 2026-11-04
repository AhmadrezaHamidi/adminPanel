using FacilityManagement.Application.Authorization;
using FacilityManagement.Application.Handler.Shared;
using MediatR;
using static OmidBank.Common.Enums;

namespace Admin.Api;

/// <summary>
/// پایهٔ کنترلرهای پنل Facility (مثل BaseIdentityApplicationApi در Identity):
///   _mediator، BaseResult (کد HTTP از EResponseStatusCode پاسخ: ۴۰۰، ۴۰۳، ۴۰۴، ۴۰۹، ۴۲۲ مثل قبل)، کاربر جاری.
/// ورود و توکن از Identity است؛ هر Action با [RequirePermission] (OmidBank.Common.Authorization) محافظت می‌شود.
/// همهٔ پاسخ‌ها JSON است، بجز دانلودها و خروجی‌ها که با FileOrError خود فایل را برمی‌گردانند (خطاها همچنان JSON).
/// </summary>
[ApiController]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public abstract class BaseFacilityAdminApi : ControllerBase
{
    protected IMediator _mediator => HttpContext.RequestServices.GetRequiredService<IMediator>();

    protected FacilityPanelUser CurrentUser => HttpContext.RequestServices.GetRequiredService<IFacilityCurrentUser>().Value;

    /// <summary>پاسخ Handler با کد HTTP متناظر.</summary>
    protected IActionResult BaseResult<T>(BaseMessageResponse<T> response) =>
        StatusCode(FacilityStatus.ToHttp(response.StatusCode), response);

    /// <summary>پاسخ دانلود: در موفقیت خود فایل (Content-Type و Content-Disposition با نام فارسی)، در خطا همان JSON معمول.</summary>
    protected IActionResult FileOrError(BaseMessageResponse<FileContentDto> response) =>
        response.IsSuccess && response.Data != null
            ? File(response.Data.Content, response.Data.ContentType, response.Data.FileName)
            : BaseResult(response);

    /// <summary>وقتی کلید لازم به ورودی بستگی دارد (Decision = Approve یا Reject).</summary>
    protected IActionResult? RequireAnywhere(string key)
    {
        if (CurrentUser.Permissions.HasAnywhere(key)) return null;
        var body = MessageResponse.GenerateMessageResponse<object?>(EResponseStatusCode.Forbidden, null);
        body.Message = "به این عملیات دسترسی ندارید.";
        return StatusCode(StatusCodes.Status403Forbidden, body);
    }
}
