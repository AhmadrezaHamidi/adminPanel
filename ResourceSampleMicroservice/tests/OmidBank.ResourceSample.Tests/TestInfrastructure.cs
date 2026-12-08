using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.BackOffice.Identity.Client;

namespace OmidBank.ResourceSample.Tests;

/// <summary>شناسه‌های نشست مثل RandomSessionIdIssuer در BackOfficeIdentity (۳۲ بایت تصادفی، Base64Url).</summary>
internal static class TestTokens
{
    public const string CookieName = "__Host-AdminPanel.Sid";
    public const string CsrfCookieName = "__Host-AdminPanel.Csrf";
    public const string CsrfHeader = "X-CSRF-Token";

    /// <summary><paramref name="userId"/> فقط برای خوانایی تست است؛ شناسهٔ نشست چیزی از کاربر ندارد.</summary>
    public static string Issue(Guid userId) => System.Buffers.Text.Base64Url.EncodeToString(
        System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
}

/// <summary>BackOfficeIdentity ساختگی: برای هر شناسهٔ نشست (کوکی) یک پاسخ، و شمارش تماس‌ها.</summary>
internal sealed class FakeBackOfficeIdentity : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, Func<HttpResponseMessage>> _answers = new();
    private int _calls;

    public int Calls => _calls;
    public string? LastClientUserAgent { get; private set; }
    public string? LastCookie { get; private set; }
    public HttpStatusCode? FailWith { get; set; }

    public void Allow(string token, PanelAccess access) => _answers[token] = () => Json(new { isSuccess = true, data = access, statusCode = 1 });

    /// <summary>همان شکلی که BackOfficeIdentity (Newtonsoft) می‌فرستد: enum عددی.</summary>
    public void AllowRaw(string token, object data) => _answers[token] = () => Json(new { isSuccess = true, data, statusCode = 1 });

    public void Deny(string token) => _answers[token] = () => new HttpResponseMessage(HttpStatusCode.Unauthorized);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Interlocked.Increment(ref _calls);
        LastClientUserAgent = request.Headers.TryGetValues("X-Client-User-Agent", out var ua) ? ua.Single() : null;
        if (FailWith is { } status)
            return Task.FromResult(new HttpResponseMessage(status));

        LastCookie = request.Headers.TryGetValues("Cookie", out var cookies) ? string.Join("; ", cookies) : null;
        var prefix = TestTokens.CookieName + "=";
        var token = LastCookie is { } c && c.StartsWith(prefix, StringComparison.Ordinal) ? c[prefix.Length..] : string.Empty;
        return Task.FromResult(_answers.TryGetValue(token, out var answer)
            ? answer()
            : new HttpResponseMessage(HttpStatusCode.Unauthorized));
    }

    private static HttpResponseMessage Json(object body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(JsonSerializer.Serialize(body, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            Encoding.UTF8, "application/json")
    };
}

/// <summary>سرویس نمونه در حافظه، با BackOfficeIdentity ساختگی. <paramref name="redis"/> خالی = فقط L1.</summary>
internal sealed class SampleApp(FakeBackOfficeIdentity backOfficeIdentity, string? redis = null, string? instance = null,
    string environment = "Testing")
    : WebApplicationFactory<Program>
{
    public FakeBackOfficeIdentity BackOfficeIdentity { get; } = backOfficeIdentity;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:Redis", redis ?? string.Empty);
        builder.UseSetting("BackOfficeIdentity:BaseUrl", "http://backoffice-identity.test");
        builder.UseSetting("BackOfficeIdentity:RevocationChannel", $"test:revoked:{instance}");
        builder.UseSetting("BackOfficeIdentity:Resilience:Retry:Delay", "00:00:00.010");
        builder.ConfigureTestServices(services =>
            services.AddHttpClient<BackOfficeIdentityAccessClient>().ConfigurePrimaryHttpMessageHandler(() => BackOfficeIdentity));
    }

    /// <summary>مثل مرورگر: کوکی نشست و کوکی CSRF؛ <paramref name="csrfHeader"/> همان چیزی است که Frontend در هدر می‌فرستد.</summary>
    public HttpClient ClientWith(string? token, string userAgent = "Mozilla/5.0 test", string? csrf = "csrf-value",
        string? csrfHeader = "csrf-value")
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        if (token is not null)
        {
            var cookie = $"{TestTokens.CookieName}={token}";
            if (csrf is not null)
                cookie += $"; {TestTokens.CsrfCookieName}={csrf}";
            client.DefaultRequestHeaders.Add("Cookie", cookie);
        }
        if (csrfHeader is not null)
            client.DefaultRequestHeaders.Add(TestTokens.CsrfHeader, csrfHeader);
        return client;
    }
}

internal static class Access
{
    public static PanelAccess Of(Guid userId, PanelScope scope = PanelScope.Global, string? scopeId = null,
        bool mustChange = false, params string[] keys) =>
        new(userId, Guid.NewGuid(), "tester", "Test User", null, scope, scopeId, keys, mustChange);
}

/// <summary>فقط وقتی متغیر محیطی REDIS_TEST_CONNECTION هست اجرا می‌شود (مثلاً localhost:6379).</summary>
public sealed class RedisFactAttribute : FactAttribute
{
    public static string? Connection => Environment.GetEnvironmentVariable("REDIS_TEST_CONNECTION");

    public RedisFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Connection))
            Skip = "Set REDIS_TEST_CONNECTION to run Redis tests.";
    }
}
