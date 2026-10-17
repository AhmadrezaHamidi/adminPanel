using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AdminPanel.E2E.Reporting;
using AdminPanel.E2E.Screenplay;

namespace AdminPanel.E2E.Abilities;

/// <summary>
/// توانایی تماس با API پنل از همان مسیر فرانت (پروکسی Vite): /api/admin → Identity، /api/facility → Facility.
/// هر بازیگر نشست (کوکی HttpOnly) خودش را دارد. هر درخواست/پاسخ برای گزارش ثبت می‌شود (Observer).
/// </summary>
public sealed class CallThePanelApi : IAbility, IDisposable
{
    public const string Admin = "/api/admin";
    public const string Facility = "/api/facility";

    private readonly HttpClient _http;
    private readonly IExchangeRecorder _recorder;
    private readonly string _actorName;

    private CallThePanelApi(string baseUrl, IExchangeRecorder recorder, string actorName)
    {
        var handler = new HttpClientHandler { CookieContainer = new CookieContainer(), UseCookies = true };
        _http = new HttpClient(handler) { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(60) };
        _http.DefaultRequestHeaders.Add("X-Panel-Csrf", "1");   // هدر ضد CSRF؛ مثل فرانت
        _recorder = recorder;
        _actorName = actorName;
    }

    public static CallThePanelApi At(string baseUrl, IExchangeRecorder recorder, string actorName) => new(baseUrl, recorder, actorName);

    public static CallThePanelApi As(Actor actor) => actor.AbilityTo<CallThePanelApi>();

    /// <summary>ورود با کپچای توسعه (devValue) — همان «ورود سریع» صفحهٔ ورود.</summary>
    public async Task<ApiResponse> SignIn(string userName, string password)
    {
        var captcha = await Get($"{Admin}/Authentication/Generate");
        captcha.ShouldSucceed("کپچا باید صادر شود");
        var devValue = captcha.Data?["devValue"]?.ToString();
        devValue.Should().NotBeNullOrEmpty("سرور توسعه باید devValue کپچا را برگرداند (DevelopmentHost)");
        return await Post($"{Admin}/Authentication/Login", new
        {
            username = userName,
            password,
            captchaToken = captcha.Data!["token"]!.ToString(),
            captchaValue = devValue,
        });
    }

    public Task<ApiResponse> Get(string path) => Send(HttpMethod.Get, path, null);
    public Task<ApiResponse> Post(string path, object? body = null) => Send(HttpMethod.Post, path, Json(body));
    public Task<ApiResponse> Put(string path, object? body) => Send(HttpMethod.Put, path, Json(body));
    public Task<ApiResponse> Delete(string path, object? body = null) => Send(HttpMethod.Delete, path, Json(body));
    public Task<ApiResponse> PostForm(string path, MultipartForm form) => Send(HttpMethod.Post, path, form.Build(), form.Describe());

    private static JsonContent? Json(object? body) => body is null ? null : JsonContent.Create(body);

    private async Task<ApiResponse> Send(HttpMethod method, string path, HttpContent? content, object? describedRequest = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        var requestText = describedRequest is not null
            ? JsonSerializer.Serialize(describedRequest, Exchange.JsonOptions)
            : content is null ? null : await content.ReadAsStringAsync();

        var watch = Stopwatch.StartNew();
        using var response = await _http.SendAsync(request);
        var raw = await response.Content.ReadAsByteArrayAsync();
        watch.Stop();

        var contentType = response.Content.Headers.ContentType?.MediaType ?? "";
        JsonNode? body = null;
        if (contentType.Contains("json") && raw.Length > 0)
        {
            try { body = JsonNode.Parse(raw); }
            catch (JsonException) { /* بدنهٔ خراب خودش یافته است؛ در گزارش خام دیده می‌شود */ }
        }

        var result = new ApiResponse(response.StatusCode, body, raw, contentType);
        _recorder.Record(new Exchange(_actorName, method.Method, path, requestText, (int)response.StatusCode, result.Describe(4000), watch.ElapsedMilliseconds));
        return result;
    }

    public void Dispose() => _http.Dispose();
}

/// <summary>سازندهٔ فرم multipart (Builder) برای ثبت شرکت، مستندات و تصمیم با پیوست.</summary>
public sealed class MultipartForm
{
    private readonly List<(string Name, string Value)> _fields = [];
    private readonly List<(string Name, string FileName, byte[] Content, string ContentType)> _files = [];

    public MultipartForm Field(string name, object? value)
    {
        if (value is not null)
            _fields.Add((name, value switch
            {
                bool b => b ? "true" : "false",
                DateOnly d => d.ToString("yyyy-MM-dd"),
                _ => value.ToString()!,
            }));
        return this;
    }

    public MultipartForm File(string name, string fileName, byte[] content, string contentType = "application/pdf")
    {
        _files.Add((name, fileName, content, contentType));
        return this;
    }

    public HttpContent Build()
    {
        var form = new MultipartFormDataContent();
        foreach (var (name, value) in _fields)
            form.Add(new StringContent(value), name);
        foreach (var (name, fileName, content, contentType) in _files)
        {
            var part = new ByteArrayContent(content);
            part.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(part, name, fileName);
        }
        return form;
    }

    public object Describe() => new
    {
        fields = _fields.Select(f => $"{f.Name}={f.Value}"),
        files = _files.Select(f => $"{f.Name}: {f.FileName} ({f.Content.Length} bytes)"),
    };
}
