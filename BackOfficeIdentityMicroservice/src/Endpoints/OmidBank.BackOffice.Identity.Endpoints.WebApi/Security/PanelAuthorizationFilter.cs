using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelAccess;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

/// <summary>
/// Resolves the session cookie once per request (session, device, roles → keys) and keeps the result for
/// <see cref="HttpRequestContext.CurrentUserId"/>. 401 without a usable session, 403 without a key or, on
/// POST/PUT/PATCH/DELETE, without the CSRF header (<see cref="PanelSessionCookies.CsrfAllows"/>).
/// The 401/403 are logged as security events by <see cref="SecurityEventMiddleware"/>.
/// </summary>
public sealed class PanelAuthorizationFilter(string[] keys, ISender sender, IRequestContext request) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        if (http.Items[HttpRequestContext.AccessItemKey] is not PanelAccessResponse access)
        {
            var result = await sender.Send(new ResolvePanelAccessQuery(request.SessionId, request.UserAgent), http.RequestAborted);
            if (!result.IsSuccess || result.Data is null)
            {
                context.Result = new UnauthorizedObjectResult(result);
                return;
            }

            access = result.Data;
            http.Items[HttpRequestContext.AccessItemKey] = access;
        }

        // After the session: without one the answer stays 401, with one a forged request (no CSRF header) is 403.
        if (!PanelSessionCookies.CsrfAllows(http.Request))
        {
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
            return;
        }

        if (keys.Any(key => !access.Keys.Contains(key, StringComparer.Ordinal)))
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
    }
}
