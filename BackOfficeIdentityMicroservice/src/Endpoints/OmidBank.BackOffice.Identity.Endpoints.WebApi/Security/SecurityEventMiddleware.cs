using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

/// <summary>
/// Pentest WSTG-LOG: every 401/403 (AccessDenied) and 429 (IpLocked) leaves a security event. Login failures are
/// already logged by the authentication service, so its paths are skipped here. A failed write never fails the request.
/// </summary>
public sealed class SecurityEventMiddleware(RequestDelegate next, ILogger<SecurityEventMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, ISecurityEventLog log, IRequestContext request)
    {
        await next(context);

        var status = context.Response.StatusCode;
        if (status is not (StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden or StatusCodes.Status429TooManyRequests))
            return;

        if (status != StatusCodes.Status429TooManyRequests
            && context.Request.Path.StartsWithSegments("/api/v1/authentication", StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            var type = status == StatusCodes.Status429TooManyRequests ? ESecurityEventType.IpLocked : ESecurityEventType.AccessDenied;
            await log.WriteNowAsync(type, false, request.CurrentUserId, null, $"HTTP {status}", CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Security event for HTTP {Status} could not be written", status);
        }
    }
}
