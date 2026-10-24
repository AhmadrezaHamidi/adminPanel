using FacilityManagement.Application.Authorization;
using FacilityManagement.Application.Handler.Shared;
using MediatR;
using static OmidBank.Common.Enums;

namespace Admin.Api;

/// <summary>
/// پایهٔ کنترلرهای پنل Facility (مثل BaseIdentityApplicationApi در Identity):
///   _mediator، BaseResult (کد HTTP از EResponseStatusCode پاسخ: ۴۰۰، ۴۰۳، ۴۰۴، ۴۰۹، ۴۲۲ مثل قبل)، کاربر جاری.
/// ورود و توکن از Identity است؛ هر Action با [RequirePermission] (FacilityManagement.Common.Authorization) محافظت می‌شود.
/// همهٔ پاسخ‌ها JSON است؛ دانلودها و خروجی‌ها FileLinkDto (لینک موقت Minio) برمی‌گردانند، نه محتوای فایل.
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

    /// <summary>وقتی کلید لازم به ورودی بستگی دارد (Decision = Approve یا Reject).</summary>
    protected IActionResult? RequireAnywhere(string key)
    {
        if (CurrentUser.Permissions.HasAnywhere(key)) return null;
        var body = MessageResponse.GenerateMessageResponse<object?>(EResponseStatusCode.Forbidden, null);
        body.Message = "به این عملیات دسترسی ندارید.";
        return StatusCode(StatusCodes.Status403Forbidden, body);
    }
}
