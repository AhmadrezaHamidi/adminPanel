// این فایل در کدهای ارسالی نبود؛ از OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs) بازنویسی شد تا پروژه Build شود.
using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.HttpClientHandler;

/// <summary>
/// لاگ ساده‌شدهٔ فراخوانی‌های HTTP بیرونی. نسخهٔ اصلی (CommonHttpLog با هدر و بدنه) در کدهای ارسالی نبود؛
/// فایل واقعی خودتان را جایگزین این کنید.
/// </summary>
public sealed class ExternalHttpLoggingHandler(ILogger<ExternalHttpLoggingHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var host = request.RequestUri?.Host;
        var path = request.RequestUri?.AbsolutePath;
        try
        {
            var response = await base.SendAsync(request, cancellationToken);
            logger.LogInformation("HTTP out {Method} {Host}{Path} status={Status} elapsed={ElapsedMs}ms",
                request.Method.Method, host, path, (int)response.StatusCode, stopwatch.ElapsedMilliseconds);
            return response;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "HTTP out {Method} {Host}{Path} failed after {ElapsedMs}ms",
                request.Method.Method, host, path, stopwatch.ElapsedMilliseconds);
            throw;
        }
    }
}
