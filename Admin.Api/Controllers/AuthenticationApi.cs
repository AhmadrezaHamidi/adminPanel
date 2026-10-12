using Admin.Api.Presentation.Attributes;
using IdentityService.Application.Contracts.Authentication;
using IdentityService.Application.Handler.Admin;
using OmidBank.Common.Attribute;
using OmidBank.Common.Attribute.V2;
using OmidBank.Common.Base.Shared;
using Swashbuckle.AspNetCore.Annotations;

namespace Admin.Api.Controllers.V1.Membership;

/// <summary>ورود، خروج، منو و اطلاعات کاربر جاری پنل.</summary>
[Route("Authentication")]
[ApiVersion("2")]
[Produces("application/json")]
[SwaggerTag("احراز هویت پنل مدیریت")]
public class AuthenticationApi : BaseIdentityApplicationApi
{
    [HttpPost("Login")]
    [Anonymous]
    [SwaggerOperation(
        OperationId = "Auth_Login",
        Summary = "ورود به پنل",
        Description = "نام کاربری، رمز و کپچا (از Generate). توکن در کوکی HttpOnly ست می‌شود و در بدنه برنمی‌گردد. " +
                      "بعد از چند تلاش ناموفق حساب موقتاً قفل می‌شود.")]
    [SwaggerResponse(StatusCodes.Status200OK, "ورود موفق", typeof(BaseMessageResponse<LoginResponse>))]
    [SwaggerResponse(StatusCodes.Status400BadRequest, "ورودی نامعتبر یا کپچای اشتباه")]
    public async Task<IActionResult> Login([FromBody] LoginQuery query)
        => BaseResult(await _mediator.Send(query));

    [HttpGet("Generate")]
    [Anonymous]
    [SwaggerOperation(OperationId = "Auth_Captcha", Summary = "دریافت کپچا",
        Description = "تصویر کپچا و شناسهٔ آن (CaptchaToken) را برمی‌گرداند. هر کپچا یک‌بارمصرف است.")]
    public async Task<IActionResult> Generate([FromQuery] GenerateCaptchaQuery request, CancellationToken cancellationToken)
        => BaseResult(await _mediator.Send(request, cancellationToken));

    [HttpGet("Me")]
    [AuthenticationUserAdminByCookie]
    [RequirePanelSession]
    [SwaggerOperation(OperationId = "Auth_Me", Summary = "اطلاعات کاربر جاری",
        Description = "نقش‌ها و مجوزهای مؤثر با دامنه. فرانت با کلید مجوز دکمه‌ها را نمایش یا مخفی می‌کند.")]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<MeDto>))]
    [SwaggerResponse(StatusCodes.Status401Unauthorized, "نشست نامعتبر")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
        => BaseResult(await _mediator.Send(new GetMeQuery(), cancellationToken));

    [HttpGet("MainMenu")]
    [AuthenticationUserAdminByCookie]
    [RequirePanelSession]
    [SwaggerOperation(OperationId = "Auth_MainMenu", Summary = "منوی کاربر جاری",
        Description = "درخت تب‌هایی که کاربر مجوز دیدنشان را دارد (از مجوزهای لحظه‌ای، نه از Claim توکن). " +
                      "تب بدون دسترسی کاملاً حذف می‌شود. ⚠ قبلاً Anonymous بود و از MainMenuQuery(Token) استفاده می‌کرد.")]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<IReadOnlyList<PanelMenuItemDto>>))]
    [SwaggerResponse(StatusCodes.Status401Unauthorized, "نشست نامعتبر یا دسترسی تغییر کرده")]
    public async Task<IActionResult> MainMenu(CancellationToken cancellationToken)
        => BaseResult(await _mediator.Send(new GetPanelMenuQuery(), cancellationToken));

    [HttpPost("ChangePassword")]
    [AuthenticationUserAdminByCookie]
    [RequirePanelSession]
    [SwaggerOperation(OperationId = "Auth_ChangePassword", Summary = "تغییر رمز توسط خود کاربر",
        Description = "رمز فعلی لازم است. بقیهٔ نشست‌های کاربر بسته می‌شود؛ نشست فعلی باز می‌ماند.")]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<bool>))]
    [SwaggerResponse(StatusCodes.Status400BadRequest, "رمز فعلی اشتباه یا رمز جدید نامعتبر")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangeOwnPasswordCommand command, CancellationToken cancellationToken)
        => BaseResult(await _mediator.Send(command with { CurrentToken = _baseRequest.RequestInfo.Token }, cancellationToken));

    [HttpPost("Logout")]
    [AuthenticationUserAdminByCookie]
    [SwaggerOperation(OperationId = "Auth_Logout", Summary = "خروج",
        Description = "نشست سمت سرور باطل و کوکی پاک می‌شود. ⚠ قبلاً GET بود.")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
        => BaseResult(await _mediator.Send(new LogoutQuery(_baseRequest.RequestInfo.Token), cancellationToken));
}
