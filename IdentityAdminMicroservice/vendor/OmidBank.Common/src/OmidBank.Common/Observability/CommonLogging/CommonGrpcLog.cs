using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.CommonLogging;

public static partial class CommonGrpcLog
{
    // ---------- Server (incoming) ----------

    [LoggerMessage(EventId = 2201, Level = LogLevel.Information,
        Message = "gRPC IN {Method} -> {StatusCode} in {ElapsedMs}ms")]
    public static partial void GrpcInUnary(ILogger logger,
        string method, int statusCode, long elapsedMs);

    [LoggerMessage(EventId = 2202, Level = LogLevel.Warning,
        Message = "Slow gRPC IN {Method} -> {StatusCode} in {ElapsedMs}ms (threshold {ThresholdMs}ms)")]
    public static partial void GrpcInSlow(ILogger logger,
        string method, int statusCode, long elapsedMs, long thresholdMs);

    [LoggerMessage(EventId = 2203, Level = LogLevel.Error,
        Message = "gRPC IN failure {Method}")]
    public static partial void GrpcInFailure(ILogger logger,
        string method, Exception exception);

    [LoggerMessage(EventId = 2210, Level = LogLevel.Information,
        Message = "gRPC IN stream started {Method}")]
    public static partial void GrpcInStreamStart(ILogger logger, string method);

    [LoggerMessage(EventId = 2211, Level = LogLevel.Information,
        Message = "gRPC IN stream ended {Method} -> {StatusCode} in {ElapsedMs}ms messages={MessageCount}")]
    public static partial void GrpcInStreamEnd(ILogger logger,
        string method, int statusCode, long elapsedMs, int messageCount);

    [LoggerMessage(EventId = 2212, Level = LogLevel.Warning,
        Message = "gRPC IN cancelled {Method}")]
    public static partial void GrpcInCancelled(ILogger logger, string method);

    [LoggerMessage(EventId = 2213, Level = LogLevel.Warning,
        Message = "gRPC IN deadline exceeded {Method}")]
    public static partial void GrpcInDeadlineExceeded(ILogger logger, string method);

    // ---------- Client (outgoing) ----------

    [LoggerMessage(EventId = 2301, Level = LogLevel.Information,
        Message = "gRPC OUT {Method} -> {StatusCode} in {ElapsedMs}ms")]
    public static partial void GrpcOutUnary(ILogger logger,
        string method, int statusCode, long elapsedMs);

    [LoggerMessage(EventId = 2302, Level = LogLevel.Warning,
        Message = "Slow gRPC OUT {Method} -> {StatusCode} in {ElapsedMs}ms (threshold {ThresholdMs}ms)")]
    public static partial void GrpcOutSlow(ILogger logger,
        string method, int statusCode, long elapsedMs, long thresholdMs);

    [LoggerMessage(EventId = 2303, Level = LogLevel.Error,
        Message = "gRPC OUT failure {Method}")]
    public static partial void GrpcOutFailure(ILogger logger,
        string method, Exception exception);

    [LoggerMessage(EventId = 2310, Level = LogLevel.Information,
        Message = "gRPC OUT stream started {Method}")]
    public static partial void GrpcOutStreamStart(ILogger logger, string method);

    [LoggerMessage(EventId = 2311, Level = LogLevel.Information,
        Message = "gRPC OUT stream ended {Method} -> {StatusCode} in {ElapsedMs}ms messages={MessageCount}")]
    public static partial void GrpcOutStreamEnd(ILogger logger,
        string method, int statusCode, long elapsedMs, int messageCount);

    [LoggerMessage(EventId = 2312, Level = LogLevel.Warning,
        Message = "gRPC OUT cancelled {Method}")]
    public static partial void GrpcOutCancelled(ILogger logger, string method);

    [LoggerMessage(EventId = 2313, Level = LogLevel.Warning,
        Message = "gRPC OUT deadline exceeded {Method}")]
    public static partial void GrpcOutDeadlineExceeded(ILogger logger, string method);

    // ---------- Common “soft signals” ----------

    [LoggerMessage(EventId = 2220, Level = LogLevel.Warning,
        Message = "gRPC status {Method} -> {StatusCode} ({Detail})")]
    public static partial void GrpcNonOkStatus(ILogger logger,
        string method, int statusCode, string? detail);

    [LoggerMessage(EventId = 2221, Level = LogLevel.Information,
        Message = "gRPC metadata sizes req={RequestBytes}B res={ResponseBytes}B (capped) {Method}")]
    public static partial void GrpcMetadataSizes(ILogger logger,
        int requestBytes, int responseBytes, string method);

    [LoggerMessage(EventId = 2222, Level = LogLevel.Warning,
        Message = "gRPC retry {Method} attempt={Attempt} dueTo={Reason}")]
    public static partial void GrpcRetry(ILogger logger,
        string method, int attempt, string reason);

    [LoggerMessage(EventId = 2223, Level = LogLevel.Debug,
        Message = "gRPC IN request headers {Method}: {Headers}")]
    public static partial void GrpcInRequestHeaders(ILogger logger, string method, object headers);

    [LoggerMessage(EventId = 2224, Level = LogLevel.Debug,
        Message = "gRPC IN request body {Method}: {Body}")]
    public static partial void GrpcInRequestBody(ILogger logger, string method, object body);

    [LoggerMessage(EventId = 2225, Level = LogLevel.Debug,
        Message = "gRPC IN response headers {Method} -> {StatusCode}: {Headers}")]
    public static partial void GrpcInResponseHeaders(ILogger logger, string method, int statusCode, object headers);

    [LoggerMessage(EventId = 2226, Level = LogLevel.Debug,
        Message = "gRPC IN response body {Method} -> {StatusCode}: {Body}")]
    public static partial void GrpcInResponseBody(ILogger logger, string method, int statusCode, object body);
}
