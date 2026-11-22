using IdentityService.Application.Handler.Admin;
using IdentityService.Application.Handler.Admin.Commands.AdminLoginWithPhoneNumber;
using IdentityService.Application.Handler.Admin.Commands.AdminVerifyLoginOtp;
using OmidBank.Common.Authorization;
using IdentityService.Contracts.Admin.CommandResponses;
using Microsoft.AspNetCore.Mvc;
using OmidBank.Common.Attribute;
using OmidBank.Common.Attribute.V2;
using OmidBank.Common.Interface;
using Swashbuckle.AspNetCore.Annotations;
using static IdentityService.Application.Handler.Admin.LoginHandler;


namespace Admin.Api.Controllers.V1.Membership;

[Route("Authentication")]
[ApiVersion("2")]
public class AuthenticationApi : BaseIdentityApplicationApi//BaseAdminApi
{
    public AuthenticationApi()
    {
    }

    [HttpPost("Login")]
    [Anonymous]
    public async Task<IActionResult> Login([FromBody] LoginQuery query)
    {
        var response = await _mediator.Send(query);
        return BaseResult(response);
    }

    /// <summary>بعد از Login، اگر Panel/Me مقدار totpPending = true داد: کد ۶ رقمی با همان توکن (پنتست WSTG-AUTH-06).</summary>
    [HttpPost("LoginTotp")]
    [RequirePermission]
    public async Task<IActionResult> LoginTotp([FromBody] LoginTotpQuery query, [FromServices] IPanelAccessProvider provider)
        => BaseResult(await _mediator.Send(query with
        {
            Token = provider.ReadToken(HttpContext) ?? "",
            PanelUserId = HttpContext.GetPanelAccess()!.PanelUserId
        }));

    // ── فعال‌سازی TOTP توسط خود کاربر (فقط نشست معتبر، کلید لازم نیست) ──
    [HttpPost("Totp/Setup")]
    [RequirePermission]
    public async Task<IActionResult> TotpSetup()
        => BaseResult(await _mediator.Send(new TotpSetupCommand(HttpContext.GetPanelAccess()!.PanelUserId)));

    [HttpPost("Totp/Enable")]
    [RequirePermission]
    public async Task<IActionResult> TotpEnable([FromBody] TotpEnableCommand command)
        => BaseResult(await _mediator.Send(command with { PanelUserId = HttpContext.GetPanelAccess()!.PanelUserId }));

    [HttpPost("Totp/Disable")]
    [RequirePermission]
    public async Task<IActionResult> TotpDisable([FromBody] TotpDisableCommand command)
        => BaseResult(await _mediator.Send(command with { PanelUserId = HttpContext.GetPanelAccess()!.PanelUserId }));

    [AnonymousAttribute]
    [HttpGet("Generate")]
    public async Task<IActionResult> Generate([FromQuery] GenerateCaptchaQuery request, CancellationToken cancellationToken)
    {
        return BaseResult(await _mediator.Send(request, cancellationToken));
    }


    [HttpPost("MainMenu")]
    [RequirePermission]
    public async Task<IActionResult> MainMenu([FromServices] IPanelAccessProvider provider, [FromServices] OmidBank.Common.Cache.IRedisCacheManager cache)
    {
        // پنتست WSTG-AUTH-06: تا کد TOTP زده نشده منو هم نمی‌دهیم
        if (TotpLoginHandler.IsPending(cache, provider.ReadToken(HttpContext)))
            return StatusCode(StatusCodes.Status403Forbidden, new { isSuccess = false, statusCode = 403, message = "اول کد ورود دومرحله‌ای را وارد کنید.", data = (object)null });

        var response = await _mediator.Send(new MainMenuQuery(_baseRequest.RequestInfo.Token));
        return BaseResult(response);
    }
    [HttpGet("Logout")]
    [RequirePermission]
    public async Task<IActionResult> LogOut()
        => BaseResult(await _mediator.Send(new LogoutQuery(_baseRequest.RequestInfo.Token)));

}