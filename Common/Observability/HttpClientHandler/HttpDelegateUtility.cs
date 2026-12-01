// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی) برگردانده شد.
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OmidBank.Common.Observability.HttpClientHandler;

public static class HttpDelegateUtility
{
    private const int MaxBodyLength = 2_000_000;

    public static async Task<string?> ReadBodyAsync(HttpContent? content, CancellationToken cancellationToken) =>
        content is null ? null : await content.ReadAsStringAsync(cancellationToken);

    public static object? CreateStructuredBody(string? body, string? mediaType)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;

        if (body.Length > MaxBodyLength)
            return new { IsTruncated = true, Length = body.Length, Value = body[..MaxBodyLength] };

        if (!IsJson(mediaType, body))
            return body;

        try
        {
            return ConvertJToken(JToken.Parse(body));
        }
        catch (JsonException)
        {
            return body;
        }
    }

    private static bool IsJson(string? mediaType, string body)
    {
        if (mediaType is not null && mediaType.Contains("json", StringComparison.OrdinalIgnoreCase))
            return true;

        var text = body.TrimStart();
        return text.StartsWith('{') || text.StartsWith('[');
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
