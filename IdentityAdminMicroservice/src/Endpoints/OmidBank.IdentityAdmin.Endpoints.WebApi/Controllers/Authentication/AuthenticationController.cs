using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Authentication;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Request;
using OmidBank.IdentityAdmin.Endpoints.WebApi.Controllers.Common;
using OmidBank.IdentityAdmin.Endpoints.WebApi.Security;

namespace OmidBank.IdentityAdmin.Endpoints.WebApi.Controllers.Authentication;

/// <summary>
/// Panel login: captcha → login (password) → [login/change-password] → login/otp (SMS code) → token (body + HttpOnly cookie).
/// </summary>
[Route("api/v1/authentication")]
public class AuthenticationController(ISender sender) : IdentityAdminController
{
    [HttpGet("captcha")]
    public async Task<IActionResult> Captcha(CancellationToken ct) =>
        Respond(await sender.Send(new IssueCaptchaQuery(), ct));

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new LoginCommand(request), ct));

    /// <summary>Only after a login whose answer said MustChangePassword; sends the SMS code afterwards.</summary>
    [HttpPost("login/change-password")]
    public async Task<IActionResult> LoginChangePassword([FromBody] LoginChangePasswordRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new LoginChangePasswordCommand(request), ct));

    [HttpPost("login/otp")]
    public async Task<IActionResult> LoginOtp([FromBody] LoginOtpRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new LoginOtpCommand(request), ct);
        if (result is { IsSuccess: true, Data.Token: not null, Data.TokenExpiresAt: not null })
            PanelTokenCookie.Write(Response, result.Data.Token, result.Data.TokenExpiresAt.Value);

        return Respond(result);
    }

    [HttpPost("login/otp/resend")]
    public async Task<IActionResult> ResendLoginOtp([FromBody] ResendLoginOtpRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new ResendLoginOtpCommand(request), ct));

    [PanelAuthorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var result = await sender.Send(new LogoutCommand(), ct);
        PanelTokenCookie.Clear(Response);
        return Respond(result);
    }

    /// <summary>«تغییر رمز من». Ends every session, this one too, so the user logs in again.</summary>
    [PanelAuthorize]
    [HttpPost("my-password")]
    public async Task<IActionResult> ChangeMyPassword([FromBody] ChangeMyPasswordRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new ChangeMyPasswordCommand(request), ct);
        if (result.IsSuccess)
            PanelTokenCookie.Clear(Response);

        return Respond(result);
    }
}
