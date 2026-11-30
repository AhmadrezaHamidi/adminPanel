using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OmidBank.Common.Observability.HttpClientHandler;

public static class HttpDelegateUtility
{
    private const int MaxBodyLength = 2000000;
    public static async Task<string?> ReadBodyAsync(HttpContent? content, CancellationToken cancellationToken)
    {
        if (content is null)
            return null;

        return await content.ReadAsStringAsync(cancellationToken);
    }

    public static object? CreateStructuredBody(string? body, string? mediaType)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;

        if (body.Length > MaxBodyLength)
        {
            return new
            {
                IsTruncated = true,
                Length = body.Length,
                Value = body[..MaxBodyLength]
            };
        }

        if (!IsJson(mediaType, body))
            return body;

        try
        {
            var token = JToken.Parse(body);
            return ConvertJToken(token);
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

        var trimmed = body.TrimStart();
        return trimmed.StartsWith('{') || trimmed.StartsWith('[');
    }

    private static object? ConvertJToken(JToken token) =>
        token.Type switch
        {
            JTokenType.Null => null,
            JTokenType.Boolean => token.Value<bool>(),
            JTokenType.Integer => token.Value<long>(),
            JTokenType.Float => token.Value<decimal>(),
            JTokenType.String => token.Value<string>(),
            JTokenType.Date => token.Value<DateTime>(),
            _ => token // JObject or JArray, for example
        };
}