using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.CommonLogging;

public static partial class CommonHttpLog
{
    [LoggerMessage(EventId = 2001, Level = LogLevel.Information,
        Message = "HTTP OUT {Method} {UrlHost}{UrlPath} -> {StatusCode} in {ElapsedMs}ms")]
    public static partial void HttpOutSummary(ILogger logger, string method, string urlHost, string urlPath, int statusCode, long elapsedMs);

    [LoggerMessage(EventId = 2002, Level = LogLevel.Warning,
        Message = "Slow HTTP OUT {Method} {UrlHost}{UrlPath} -> {StatusCode} in {ElapsedMs}ms (threshold {ThresholdMs}ms)")]
    public static partial void HttpOutSlow(ILogger logger, string method, string urlHost, string urlPath, int statusCode, long elapsedMs, long thresholdMs);

    [LoggerMessage(EventId = 2003, Level = LogLevel.Error,
        Message = "HTTP OUT failure {Method} {UrlHost}{UrlPath} -> {StatusCode} in {ElapsedMs}ms")]
    public static partial void HttpOutFailure(ILogger logger, string method, string urlHost, string urlPath, int statusCode, long elapsedMs, Exception exception);

    [LoggerMessage(EventId = 2004, Level = LogLevel.Debug,
        Message = "HTTP OUT request headers {Method} {UrlHost}{UrlPath}: {Headers}")]
    public static partial void HttpOutRequestHeaders(ILogger logger, string method, string urlHost, string urlPath, object headers);

    [LoggerMessage(EventId = 2005, Level = LogLevel.Debug,
        Message = "HTTP OUT request body {Method} {UrlHost}{UrlPath}: {Body}")]
    public static partial void HttpOutRequestBody(ILogger logger, string method, string urlHost, string urlPath, object body);

    [LoggerMessage(EventId = 2006, Level = LogLevel.Debug,
        Message = "HTTP OUT response headers {Method} {UrlHost}{UrlPath} -> {StatusCode}: {Headers}")]
    public static partial void HttpOutResponseHeaders(ILogger logger, string method, string urlHost, string urlPath, int statusCode, object headers);

    [LoggerMessage(EventId = 2007, Level = LogLevel.Debug,
        Message = "HTTP OUT response body {Method} {UrlHost}{UrlPath} -> {StatusCode}: {Body}")]
    public static partial void HttpOutResponseBody(ILogger logger, string method, string urlHost, string urlPath, int statusCode, object body);
    
    // Incoming HTTP (ASP.NET Core) – if you’re not using SerilogRequestLogging summaries
    [LoggerMessage(EventId = 2101, Level = LogLevel.Information,
        Message = "HTTP IN {Method} {Route} -> {StatusCode} in {ElapsedMs}ms")]
    public static partial void HttpInSummary(ILogger logger, string method, string route, int statusCode, long elapsedMs);
    
    [LoggerMessage(EventId = 2102, Level = LogLevel.Warning,
        Message = "Slow HTTP IN {Method} {UrlHost}{UrlPath} -> {StatusCode} in {ElapsedMs}ms (threshold {ThresholdMs}ms)")]
    public static partial void HttpInSlow(ILogger logger, string method, string urlHost, string urlPath, int statusCode, long elapsedMs, long thresholdMs);

    [LoggerMessage(EventId = 2103, Level = LogLevel.Error,
        Message = "HTTP IN failure ({Type}) {Method} {UrlHost}{UrlPath} -> {StatusCode} ")]
    public static partial void HttpInFailure(ILogger logger, string method, string urlHost, string urlPath, string type, int statusCode, Exception exception);
    
    [LoggerMessage(EventId = 2102, Level = LogLevel.Debug,
        Message = "HTTP IN request headers {Method} {Route}: {Headers}")]
    public static partial void HttpInRequestHeaders(ILogger logger, string method, string route, object headers);

    [LoggerMessage(EventId = 2103, Level = LogLevel.Debug,
        Message = "HTTP IN request body {Method} {Route}: {Body}")]
    public static partial void HttpInRequestBody(ILogger logger, string method, string route, object body);

    [LoggerMessage(EventId = 2104, Level = LogLevel.Debug,
        Message = "HTTP IN response headers {Method} {Route} -> {StatusCode}: {Headers}")]
    public static partial void HttpInResponseHeaders(ILogger logger, string method, string route, int statusCode, object headers);

    [LoggerMessage(EventId = 2105, Level = LogLevel.Debug,
        Message = "HTTP IN response body {Method} {Route} -> {StatusCode}: {Body}")]
    public static partial void HttpInResponseBody(ILogger logger, string method, string route, int statusCode, object body);
}