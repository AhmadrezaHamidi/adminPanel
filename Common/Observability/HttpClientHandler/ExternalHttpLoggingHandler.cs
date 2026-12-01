// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی) برگردانده شد.
using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.Logging;
using OmidBank.Common.Observability.CommonLogging;

namespace OmidBank.Common.Observability.HttpClientHandler;

public sealed class ExternalHttpLoggingHandler(ILogger<ExternalHttpLoggingHandler> logger) : DelegatingHandler
{
    private const int MaxBodyLength = 8000;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var activity = Activity.Current;
        var method = request.Method.Method;
        var host = request.RequestUri!.Host;
        var path = request.RequestUri.PathAndQuery;

        var requestBody = HttpDelegateUtility.CreateStructuredBody(
            await HttpDelegateUtility.ReadBodyAsync(request.Content, cancellationToken),
            request.Content?.Headers.ContentType?.MediaType);
        CommonHttpLog.HttpOutRequestHeaders(logger, method, host, path, request.Headers);
        CommonHttpLog.HttpOutRequestBody(logger, method, host, path, requestBody!);

        try
        {
            var response = await base.SendAsync(request, cancellationToken);
            var responseBody = HttpDelegateUtility.CreateStructuredBody(
                await HttpDelegateUtility.ReadBodyAsync(response.Content, cancellationToken),
                response.Content.Headers.ContentType?.MediaType);
            stopwatch.Stop();

            activity?.SetTag("external.http.status_code", (int)response.StatusCode);
            activity?.SetTag("external.http.duration_ms", stopwatch.ElapsedMilliseconds);
            CommonHttpLog.HttpOutSummary(logger, method, host, path, (int)response.StatusCode, stopwatch.ElapsedMilliseconds);
            CommonHttpLog.HttpOutResponseHeaders(logger, method, host, path, (int)response.StatusCode, response.Headers);
            CommonHttpLog.HttpOutResponseBody(logger, method, host, path, (int)response.StatusCode, responseBody!);
            return response;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            var statusCode = (int)(ex is HttpRequestException { StatusCode: { } code } ? code : (HttpStatusCode)0);
            activity?.SetTag("external.http.status_code", statusCode);
            CommonHttpLog.HttpOutFailure(logger, method, host, path, statusCode, stopwatch.ElapsedMilliseconds, ex);
            throw;
        }
    }
}
