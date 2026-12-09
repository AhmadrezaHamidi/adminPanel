using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>
/// HTTP client of the API, as the panel uses it: a fixed browser User-Agent and, once signed in, the session cookies
/// (kept by the factory's cookie container) plus the CSRF header on every POST/PUT/DELETE.
/// Bodies go through Newtonsoft, like the host's own formatters.
/// </summary>
public sealed class ApiClient
{
    public const string DefaultUserAgent = "BackOfficeIdentity.IntegrationTest/1.0";

    /// <summary>A failed <c>Result&lt;bool&gt;</c> carries <c>"data": null</c>.</summary>
    private static readonly JsonSerializerSettings Json = new() { NullValueHandling = NullValueHandling.Ignore };

    public ApiClient(HttpClient http, string userAgent)
    {
        Http = http;
        Http.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
    }

    public HttpClient Http { get; }

    /// <summary>The HttpOnly session cookie's value (tests only: a browser's script never sees it).</summary>
    public string? SessionId { get; private set; }

    /// <summary>The CSRF cookie's value, sent back as <c>X-CSRF-Token</c>, like the frontend does.</summary>
    public string? Csrf { get; private set; }

    /// <summary>Remembers the cookies that login/otp set; the cookie container already sends them.</summary>
    public ApiClient Remember(HttpResponseHeaders loginAnswer)
    {
        SessionId = CookieValue(loginAnswer, PanelSessionCookies.SessionName);
        Csrf = CookieValue(loginAnswer, PanelSessionCookies.CsrfName);
        return this;
    }

    /// <summary>Sends another client's session cookie by hand (a stolen cookie, or a service forwarding it).</summary>
    public ApiClient WithSession(string sessionId, string? csrf = null)
    {
        SessionId = sessionId;
        Csrf = csrf;
        var cookie = $"{PanelSessionCookies.SessionName}={sessionId}";
        if (csrf is not null)
            cookie += $"; {PanelSessionCookies.CsrfName}={csrf}";
        Http.DefaultRequestHeaders.Remove("Cookie");
        Http.DefaultRequestHeaders.Add("Cookie", cookie);
        return this;
    }

    public static string? CookieValue(HttpResponseHeaders headers, string name) =>
        headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.Where(c => c.StartsWith(name + "=", StringComparison.Ordinal))
                .Select(c => c[(name.Length + 1)..].Split(';')[0])
                .LastOrDefault(v => v.Length > 0)
            : null;

    public Task<ApiResponse<T>> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url, null);

    public Task<ApiResponse<T>> PostAsync<T>(string url, object? body = null) => SendAsync<T>(HttpMethod.Post, url, body ?? new { });

    public Task<ApiResponse<T>> PutAsync<T>(string url, object body) => SendAsync<T>(HttpMethod.Put, url, body);

    /// <summary>The password of the signed-in user; with it a 403 <c>Session-StepUpRequired</c> is answered by a step-up and one retry.</summary>
    public string? Password { get; set; }

    /// <summary>Tests of the step-up itself turn this off to see the raw 403.</summary>
    public bool AutoStepUp { get; set; } = true;

    public async Task<ApiResponse<T>> SendAsync<T>(HttpMethod method, string url, object? body)
    {
        var answer = await SendOnceAsync<T>(method, url, body);
        if (!AutoStepUp || Password is null || answer.Status != System.Net.HttpStatusCode.Forbidden
            || answer.Body?.Error?.Code != RequireStepUpFilter.ErrorCode)
            return answer;

        (await SendOnceAsync<int>(HttpMethod.Post, Routes.Auth.StepUp, new { Password })).ShouldSucceed();
        return await SendOnceAsync<T>(method, url, body);
    }

    public async Task<ApiResponse<T>> SendOnceAsync<T>(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);
        if (Csrf is not null && method != HttpMethod.Get)
            request.Headers.Add(PanelSessionCookies.CsrfHeader, Csrf);
        if (body is not null)
            request.Content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");

        using var response = await Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        var result = text.TrimStart().StartsWith('{') ? JsonConvert.DeserializeObject<ApiResult<T>>(text, Json) : null;
        return new ApiResponse<T>(response.StatusCode, result, response.Headers);
    }
}
