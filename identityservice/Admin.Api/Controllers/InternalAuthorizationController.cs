using Admin.Api.Presentation.Attributes;
using IdentityService.Application.Contracts.Authentication;
using OmidBank.Common.Attribute;
using OmidBank.Common.Base.Shared;
using Swashbuckle.AspNetCore.Annotations;

namespace Admin.Api.Controllers.V2.Internal;

/// <summary>Endpointهای سرویس‌به‌سرویس. از بیرون شبکه در دسترس نباشد (Gateway آن را منتشر نکند).</summary>
[Route("Internal/Authorization")]
[ApiVersion("2")]
[Produces("application/json")]
[Anonymous]
[InternalApiKey]
[SwaggerTag("داخلی — احراز مجوز برای Facility")]
public class InternalAuthorizationController : BaseIdentityApplicationApi
{
    [HttpPost("Resolve")]
    [SwaggerOperation(OperationId = "Internal_ResolveSession", Summary = "توکن کاربر پنل ← کاربر و مجوزهای لحظه‌ای",
        Description = "Facility برای هر درخواست (یا با کش چندثانیه‌ای) صدا می‌زند. هدر X-Api-Key لازم است. " +
                      "پاسخ Unauthorized یعنی نشست باطل است (توکن نامعتبر، کاربر غیرفعال، یا دسترسی تغییر کرده).")]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PanelSessionDto>))]
    [SwaggerResponse(StatusCodes.Status401Unauthorized, "کلید API نامعتبر")]
    public async Task<IActionResult> Resolve([FromBody] ResolvePanelSessionQuery query, CancellationToken ct)
        => BaseResult(await _mediator.Send(query, ct));
}
