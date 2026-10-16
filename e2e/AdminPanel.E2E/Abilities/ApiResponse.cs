using System.Net;

namespace AdminPanel.E2E.Abilities;

/// <summary>
/// پاسخ یکپارچهٔ هر دو سرویس: { isSuccess, statusCode, message, data }.
/// موفق یعنی HTTP 2xx و isSuccess (اگر بود) true.
/// </summary>
public sealed class ApiResponse
{
    public ApiResponse(HttpStatusCode status, JsonNode? body, byte[] raw, string contentType)
    {
        Status = status;
        Body = body;
        Raw = raw;
        ContentType = contentType;
    }

    public HttpStatusCode Status { get; }
    public JsonNode? Body { get; }
    public byte[] Raw { get; }
    public string ContentType { get; }

    public bool IsSuccess => (int)Status is >= 200 and < 300 && (Body?["isSuccess"]?.GetValue<bool>() ?? true);

    /// <summary>بخش data پاسخ (یا کل بدنه اگر قالب پایه نبود).</summary>
    public JsonNode? Data => Body is JsonObject o && o.ContainsKey("data") ? o["data"] : Body;

    public string? Message => Body?["message"]?.ToString();

    /// <summary>آیتم‌های یک لیست؛ هم آرایهٔ ساده هم صفحه‌بندی { items } یا { page: { items } }.</summary>
    public IReadOnlyList<JsonNode> Items
    {
        get
        {
            var data = Data;
            var array = data as JsonArray ?? data?["items"] as JsonArray ?? data?["page"]?["items"] as JsonArray;
            return array?.Where(n => n is not null).Select(n => n!).ToList() ?? [];
        }
    }

    public ApiResponse ShouldSucceed(string because)
    {
        IsSuccess.Should().BeTrue($"{because} — پاسخ {(int)Status}: {Describe()}");
        return this;
    }

    public ApiResponse ShouldBeForbidden(string because)
    {
        Status.Should().Be(HttpStatusCode.Forbidden, $"{because} — پاسخ: {Describe()}");
        return this;
    }

    public ApiResponse ShouldBeRejected(string because)
    {
        IsSuccess.Should().BeFalse($"{because} — پاسخ {(int)Status}: {Describe()}");
        ((int)Status).Should().BeLessThan(500, $"{because}: ورودی نادرست نباید خطای سرور بدهد — {Describe()}");
        return this;
    }

    public string Describe(int max = 400)
    {
        var text = Body?.ToJsonString(new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })
                   ?? (ContentType.Contains("json") || ContentType.StartsWith("text") ? System.Text.Encoding.UTF8.GetString(Raw) : $"<{ContentType} {Raw.Length} bytes>");
        return text.Length > max ? text[..max] + "…" : text;
    }
}
