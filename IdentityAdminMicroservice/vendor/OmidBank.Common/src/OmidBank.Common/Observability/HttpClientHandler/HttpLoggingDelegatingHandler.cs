using System.Net.Http;
using OmidBank.Common.Observability.CommonLogging;

namespace OmidBank.Common.Observability.HttpClientHandler;

using System.Diagnostics;
using Microsoft.Extensions.Logging;

public sealed class ExternalHttpLoggingHandler(ILogger<ExternalHttpLoggingHandler> logger) : DelegatingHandler
{
    private const int MaxBodyLength = 8_000;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var activity = Activity.Current;

        var requestBodyString = await HttpDelegateUtility.ReadBodyAsync(request.Content, cancellationToken);
        var requestBody = HttpDelegateUtility.CreateStructuredBody(requestBodyString, request.Content?.Headers.ContentType?.MediaType);
        
        CommonHttpLog.HttpOutRequestHeaders(logger, request.Method.Method, request.RequestUri!.Host, request.RequestUri.PathAndQuery, request.Headers);
        CommonHttpLog.HttpOutRequestBody(logger, request.Method.Method, request.RequestUri!.Host, request.RequestUri.PathAndQuery, requestBody);
        try
        {
            var response = await base.SendAsync(request, cancellationToken);
            var responseBodyString = await HttpDelegateUtility.ReadBodyAsync(response.Content, cancellationToken);
            var responseBody = HttpDelegateUtility.CreateStructuredBody(responseBodyString, response.Content.Headers.ContentType?.MediaType);

            stopwatch.Stop();
            activity?.SetTag("external.http.status_code", (int)response.StatusCode);
            activity?.SetTag("external.http.duration_ms", stopwatch.ElapsedMilliseconds);
            CommonHttpLog.HttpOutSummary(logger, request.Method.Method, request.RequestUri!.Host, request.RequestUri.PathAndQuery, (int)response.StatusCode, stopwatch.ElapsedMilliseconds);
            CommonHttpLog.HttpOutResponseHeaders(logger, request.Method.Method, request.RequestUri!.Host, request.RequestUri.PathAndQuery, (int)response.StatusCode, response.Headers);
            CommonHttpLog.HttpOutResponseBody(logger, request.Method.Method, request.RequestUri!.Host, request.RequestUri.PathAndQuery, (int)response.StatusCode, responseBody);
            return response;
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            var statusCode = exception is HttpRequestException { StatusCode: { } httpStatus }
                ? (int)httpStatus
                : 0;
            activity?.SetTag("external.http.status_code", statusCode);
            CommonHttpLog.HttpOutFailure(logger, request.Method.Method, request.RequestUri!.Host, request.RequestUri.PathAndQuery, statusCode, stopwatch.ElapsedMilliseconds, exception);
            throw;
        }
    }
}

