// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی) برگردانده شد.
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OmidBank.Common.Observability.Middlewares;

public static class MiddlewareUtility
{
    public const int MaxBodyLength = 2_000_000;

    private static readonly HashSet<string> AllowedHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Content-Type", "Content-Length", "Accept", "User-Agent", "X-Request-Id", "X-Correlation-Id", "Traceparent",
        "grpc-timeout", "grpc-encoding", "grpc-accept-encoding", "grpc-status", "grpc-message"
    };

    public static Dictionary<string, string[]> GetSafeHeaders(IEnumerable<KeyValuePair<string, IEnumerable<string>>> headers) =>
        headers.Where(x => AllowedHeaders.Contains(x.Key))
            .ToDictionary(x => x.Key, x => x.Value.Take(10).ToArray(), StringComparer.OrdinalIgnoreCase);

    public static Dictionary<string, string[]> GetSafeHeaders(IHeaderDictionary headers) =>
        headers.Where(header => AllowedHeaders.Contains(header.Key))
            .ToDictionary(
                header => header.Key,
                header => header.Value.Where(value => !string.IsNullOrWhiteSpace(value)).Take(10).ToArray()!,
                StringComparer.OrdinalIgnoreCase);

    public static bool IsGrpc(HttpContext context) =>
        Classify(GetMediaType(context.Request.ContentType)) == HttpBodyKind.Grpc;

    public static bool ShouldBufferResponse(HttpContext context)
    {
        if (IsGrpc(context) || context.WebSockets.IsWebSocketRequest)
            return false;

        return !context.Request.Headers.Accept.ToString().Contains("text/event-stream", StringComparison.OrdinalIgnoreCase);
    }

    public static string? GetMediaType(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
            return null;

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
            || mediaType.Equals("application/javascript", StringComparison.OrdinalIgnoreCase)
            || mediaType.Equals("application/xml", StringComparison.OrdinalIgnoreCase))
            return HttpBodyKind.Text;
        return HttpBodyKind.Binary;
    }

    public static int GetGrpcStatusCode(HttpContext context)
    {
        if (TryParseGrpcStatus(context.Response.Headers, out var status))
            return status;

        var trailers = context.Features.Get<IHttpResponseTrailersFeature>()?.Trailers;
        if (trailers is not null && TryParseGrpcStatus(trailers, out var trailerStatus))
            return trailerStatus;

        return context.Response.StatusCode != 200 ? 2 : 0;
    }

    public static async Task<object?> ReadStructuredRequestBody(HttpContext context, CancellationToken cancellationToken = default)
    {
        var mediaType = GetMediaType(context.Request.ContentType);
        var kind = Classify(mediaType);
        if (kind == HttpBodyKind.None && context.Request.ContentLength is null or 0)
            return null;

        if (ShouldSkipBodyRead(kind, context.Request.ContentLength))
            return DescribeBody(kind, mediaType, context.Request.ContentLength);

        return ToStructuredBody(await ReadRequestBytesAsync(context.Request, cancellationToken), kind, mediaType);
    }

    public static async Task<object?> ReadStructuredResponseBody(HttpContext context, CancellationToken cancellationToken = default)
    {
        var mediaType = GetMediaType(context.Response.ContentType);
        var kind = Classify(mediaType);
        if (!context.Response.Body.CanSeek)
            return DescribeBody(kind, mediaType, null);

        if (ShouldSkipBodyRead(kind, context.Response.Body.Length))
            return DescribeBody(kind, mediaType, context.Response.Body.Length);

        return ToStructuredBody(await ReadResponseBytesAsync(context.Response, cancellationToken), kind, mediaType);
    }

    public static async Task<string> ReadRequestBodyAsync(HttpRequest request, CancellationToken cancellationToken = default) =>
        Encoding.UTF8.GetString(await ReadRequestBytesAsync(request, cancellationToken));

    public static async Task<string> ReadResponseBodyAsync(HttpResponse response, CancellationToken cancellationToken = default) =>
        Encoding.UTF8.GetString(await ReadResponseBytesAsync(response, cancellationToken));

    public static bool CanReadBody(HttpRequest request)
    {
        if (request.ContentLength == 0)
            return false;

        return Classify(GetMediaType(request.ContentType)) is HttpBodyKind.Json or HttpBodyKind.Text or HttpBodyKind.Xml
            or HttpBodyKind.Form or HttpBodyKind.Grpc;
    }

    public static bool CanReadBody(HttpResponse response) =>
        Classify(GetMediaType(response.ContentType)) is HttpBodyKind.Json or HttpBodyKind.Text or HttpBodyKind.Xml or HttpBodyKind.Form;

    public static object? ToStructuredBody(string body) =>
        ToStructuredBody(Encoding.UTF8.GetBytes(body), HttpBodyKind.Json, "application/json");

    public static string NormalizeJsonUnicode(string rawJson)
    {
        try
        {
            var token = JToken.Parse(rawJson);
            using var stringWriter = new StringWriter();
            using var jsonWriter = new JsonTextWriter(stringWriter);
            jsonWriter.Formatting = Formatting.None;
            jsonWriter.StringEscapeHandling = StringEscapeHandling.Default;
            token.WriteTo(jsonWriter);
            return stringWriter.ToString();
        }
        catch (JsonReaderException)
        {
            return rawJson;
        }
    }

    private static bool ShouldSkipBodyRead(HttpBodyKind kind, long? contentLength) =>
        kind is HttpBodyKind.Multipart or HttpBodyKind.Binary || contentLength > MaxBodyLength;

    private static object DescribeBody(HttpBodyKind kind, string? mediaType, long? contentLength) =>
        new
        {
            Kind = kind.ToString(),
            ContentType = mediaType,
            Length = contentLength,
            IsTruncated = contentLength > MaxBodyLength
        };

    private static object? ToStructuredBody(byte[] bytes, HttpBodyKind kind, string? mediaType)
    {
        if (bytes.Length == 0)
            return null;

        if (bytes.Length > MaxBodyLength)
            return DescribeBody(kind, mediaType, bytes.Length);

        return kind switch
        {
            HttpBodyKind.Json => ParseJson(Encoding.UTF8.GetString(bytes)),
            HttpBodyKind.Text or HttpBodyKind.Xml => Encoding.UTF8.GetString(bytes),
            HttpBodyKind.Form => ParseForm(Encoding.UTF8.GetString(bytes)),
            HttpBodyKind.Multipart or HttpBodyKind.Binary or HttpBodyKind.Grpc => DescribeBody(kind, mediaType, bytes.Length),
            _ => ParseJson(Encoding.UTF8.GetString(bytes))
        };
    }

    private static object? ParseJson(string body)
    {
        try
        {
            return ConvertJToken(JToken.Parse(body));
        }
        catch (JsonException)
        {
            return body;
        }
    }

    private static object ParseForm(string body) =>
        QueryHelpers.ParseQuery(body).ToDictionary(pair => pair.Key, pair => pair.Value.ToString(), StringComparer.OrdinalIgnoreCase);

    private static async Task<byte[]> ReadRequestBytesAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        request.EnableBuffering();
        if (request.Body.CanSeek) request.Body.Position = 0;
        using var buffer = new MemoryStream();
        await request.Body.CopyToAsync(buffer, cancellationToken);
        if (request.Body.CanSeek) request.Body.Position = 0;
        return buffer.ToArray();
    }

    private static async Task<byte[]> ReadResponseBytesAsync(HttpResponse response, CancellationToken cancellationToken)
    {
        if (response.Body.CanSeek) response.Body.Position = 0;
        using var buffer = new MemoryStream();
        await response.Body.CopyToAsync(buffer, cancellationToken);
        if (response.Body.CanSeek) response.Body.Position = 0;
        return buffer.ToArray();
    }

    private static bool TryParseGrpcStatus(IHeaderDictionary headers, out int status)
    {
        status = 0;
        return headers.TryGetValue("grpc-status", out var value) && int.TryParse(value, out status);
    }

    private static object? ConvertJToken(JToken token) => token.Type switch
    {
        JTokenType.Null => null,
        JTokenType.Boolean => (JToken?)token.Value<bool>(),
        JTokenType.Integer => (JToken?)token.Value<long>(),
        JTokenType.Float => (JToken?)token.Value<decimal>(),
        JTokenType.String => (JToken?)token.Value<string>(),
        JTokenType.Date => (JToken?)token.Value<DateTime>(),
        _ => token
    };
}
