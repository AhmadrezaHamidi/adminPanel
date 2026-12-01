// این فایل در کدهای ارسالی نبود؛ از OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs) بازنویسی شد تا پروژه Build شود.
using System.Text;
using Microsoft.AspNetCore.Http;

namespace OmidBank.Common.Observability.Middlewares;

/// <summary>فقط بخشی که میان‌افزارها و Interceptorها لازم دارند.</summary>
public static class MiddlewareUtility
{
    private static readonly HashSet<string> AllowedHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Content-Type", "Content-Length", "Accept", "User-Agent", "X-Request-Id", "X-Correlation-Id", "Traceparent",
        "grpc-timeout", "grpc-encoding", "grpc-accept-encoding", "grpc-status", "grpc-message"
    };

    public static Dictionary<string, string[]> GetSafeHeaders(IEnumerable<KeyValuePair<string, IEnumerable<string>>> headers) =>
        headers.Where(x => AllowedHeaders.Contains(x.Key))
            .ToDictionary(x => x.Key, x => x.Value.Take(10).ToArray(), StringComparer.OrdinalIgnoreCase);

    public static bool ShouldBufferResponse(HttpContext context) =>
        !IsGrpc(context)
        && !context.WebSockets.IsWebSocketRequest
        && !context.Request.Headers.Accept.ToString().Contains("text/event-stream", StringComparison.OrdinalIgnoreCase);

    public static bool CanReadBody(HttpRequest request) =>
        request.ContentLength != 0
        && Classify(GetMediaType(request.ContentType)) is HttpBodyKind.Json or HttpBodyKind.Text or HttpBodyKind.Xml or HttpBodyKind.Form;

    public static bool IsGrpc(HttpContext context) =>
        Classify(GetMediaType(context.Request.ContentType)) == HttpBodyKind.Grpc;

    public static string? GetMediaType(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType)) return null;
        var index = contentType.IndexOf(';');
        return index >= 0 ? contentType[..index].Trim() : contentType.Trim();
    }

    public static HttpBodyKind Classify(string? mediaType)
    {
        if (string.IsNullOrWhiteSpace(mediaType)) return HttpBodyKind.None;
        if (mediaType.StartsWith("application/grpc", StringComparison.OrdinalIgnoreCase)) return HttpBodyKind.Grpc;
        if (mediaType.Contains("json", StringComparison.OrdinalIgnoreCase)) return HttpBodyKind.Json;
        if (mediaType.Equals("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase)) return HttpBodyKind.Form;
        if (mediaType.StartsWith("multipart/", StringComparison.OrdinalIgnoreCase)) return HttpBodyKind.Multipart;
        if (mediaType.Contains("xml", StringComparison.OrdinalIgnoreCase)) return HttpBodyKind.Xml;
        if (mediaType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
            || mediaType.Equals("application/javascript", StringComparison.OrdinalIgnoreCase))
            return HttpBodyKind.Text;
        return HttpBodyKind.Binary;
    }

    public static async Task<string> ReadRequestBodyAsync(HttpRequest request, CancellationToken cancellationToken = default)
    {
        request.EnableBuffering();
        if (request.Body.CanSeek) request.Body.Position = 0;
        using var buffer = new MemoryStream();
        await request.Body.CopyToAsync(buffer, cancellationToken);
        if (request.Body.CanSeek) request.Body.Position = 0;
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    public static async Task<string> ReadResponseBodyAsync(HttpResponse response, CancellationToken cancellationToken = default)
    {
        if (response.Body.CanSeek) response.Body.Position = 0;
        using var buffer = new MemoryStream();
        await response.Body.CopyToAsync(buffer, cancellationToken);
        if (response.Body.CanSeek) response.Body.Position = 0;
        return Encoding.UTF8.GetString(buffer.ToArray());
    }
}
