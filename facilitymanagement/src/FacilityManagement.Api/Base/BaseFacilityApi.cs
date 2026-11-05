using FacilityManagement.Application.Handler.Shared;

namespace FacilityManagement.Api;

/// <summary>پایهٔ کنترلرهای داخلی Facility (مثل BaseIdentityApi): _mediator و BaseResult با کد HTTP متناظر پاسخ.</summary>
[ApiController]
[Produces("application/json")]
public abstract class BaseFacilityApi : ControllerBase
{
    protected IMediator _mediator => HttpContext.RequestServices.GetRequiredService<IMediator>();

    protected IActionResult BaseResult<T>(BaseMessageResponse<T> response) =>
        StatusCode(FacilityStatus.ToHttp(response.StatusCode), response);
}
