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

namespace OmidBank.FacilityContracts.Tests;

/// <summary>شناسه‌های نشست مثل RandomSessionIdIssuer در BackOfficeIdentity (۳۲ بایت تصادفی، Base64Url).</summary>
internal static class TestTokens
{
    public const string CookieName = "__Host-AdminPanel.Sid";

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

        var cookie = request.Headers.TryGetValues("Cookie", out var cookies) ? string.Join("; ", cookies) : string.Empty;
        var prefix = TestTokens.CookieName + "=";
        var token = cookie.StartsWith(prefix, StringComparison.Ordinal) ? cookie[prefix.Length..] : string.Empty;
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

/// <summary>سرویس قرارداد در حافظه با منبع نمونه و BackOfficeIdentity ساختگی.</summary>
internal sealed class ContractsApp(FakeBackOfficeIdentity backOfficeIdentity, int maxFiles = 50, int downloadsPerMinute = 30)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Redis", string.Empty);
        builder.UseSetting("BackOfficeIdentity:BaseUrl", "http://backoffice-identity.test");
        builder.UseSetting("BackOfficeIdentity:Resilience:Retry:Delay", "00:00:00.010");
        builder.UseSetting("FacilityContracts:UseSampleSource", "true");
        builder.UseSetting("FacilityContracts:MaxFilesPerArchive", maxFiles.ToString());
        builder.UseSetting("FacilityContracts:DownloadsPerMinute", downloadsPerMinute.ToString());
        builder.ConfigureTestServices(services =>
            services.AddHttpClient<BackOfficeIdentityAccessClient>().ConfigurePrimaryHttpMessageHandler(() => backOfficeIdentity));
    }

    /// <summary>کاربری با این محدوده و کلیدها، و کلاینتی که کوکی نشستش را می‌فرستد.</summary>
    public static (ContractsApp App, HttpClient Client) For(PanelScope scope, string? scopeId, int maxFiles = 50,
        int downloadsPerMinute = 30, params string[] keys)
    {
        var userId = Guid.NewGuid();
        var token = TestTokens.Issue(userId);
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, new PanelAccess(userId, Guid.NewGuid(), "tester", "Test User", scopeId, scope, scopeId, keys, false));
        var app = new ContractsApp(fake, maxFiles, downloadsPerMinute);
        var client = app.CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 test");
        client.DefaultRequestHeaders.Add("Cookie", $"{TestTokens.CookieName}={token}");
        return (app, client);
    }
}
