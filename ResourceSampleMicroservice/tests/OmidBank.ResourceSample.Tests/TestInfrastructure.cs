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
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OmidBank.AdminPanel.Client;

namespace OmidBank.ResourceSample.Tests;

/// <summary>توکن‌هایی مثل JwtAccessTokenIssuer در AdminPanel.</summary>
internal static class TestTokens
{
    public const string Key = "test-only-signing-key-0123456789-abcdefghij";
    public const string Issuer = "OmidBank.AdminPanel";
    public const string Audience = "OmidBank.Panel";

    public static string Issue(Guid userId, TimeSpan? lifetime = null, string key = Key, string issuer = Issuer)
    {
        var now = DateTime.UtcNow;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = Audience,
            Subject = new ClaimsIdentity([
                new Claim("sub", userId.ToString()),
                new Claim("jti", Guid.NewGuid().ToString("N")),
                new Claim("unique_name", "tester")
            ]),
            NotBefore = now.AddMinutes(-1),
            IssuedAt = now.AddMinutes(-1),
            Expires = now.Add(lifetime ?? TimeSpan.FromHours(1)),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                SecurityAlgorithms.HmacSha256)
        });
    }
}

/// <summary>AdminPanel ساختگی: برای هر توکن یک پاسخ، و شمارش تماس‌ها.</summary>
internal sealed class FakeAdminPanel : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, Func<HttpResponseMessage>> _answers = new();
    private int _calls;

    public int Calls => _calls;
    public string? LastClientUserAgent { get; private set; }
    public HttpStatusCode? FailWith { get; set; }

    public void Allow(string token, PanelAccess access) => _answers[token] = () => Json(new { isSuccess = true, data = access, statusCode = 1 });

    /// <summary>همان شکلی که AdminPanel (Newtonsoft) می‌فرستد: enum عددی.</summary>
    public void AllowRaw(string token, object data) => _answers[token] = () => Json(new { isSuccess = true, data, statusCode = 1 });

    public void Deny(string token) => _answers[token] = () => new HttpResponseMessage(HttpStatusCode.Unauthorized);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Interlocked.Increment(ref _calls);
        LastClientUserAgent = request.Headers.TryGetValues("X-Client-User-Agent", out var ua) ? ua.Single() : null;
        if (FailWith is { } status)
            return Task.FromResult(new HttpResponseMessage(status));

        var token = request.Headers.Authorization?.Parameter ?? string.Empty;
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

/// <summary>سرویس نمونه در حافظه، با AdminPanel ساختگی. <paramref name="redis"/> خالی = فقط L1.</summary>
internal sealed class SampleApp(FakeAdminPanel adminPanel, string? redis = null, string? instance = null)
    : WebApplicationFactory<Program>
{
    public FakeAdminPanel AdminPanel { get; } = adminPanel;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Redis", redis ?? string.Empty);
        builder.UseSetting("AdminPanel:BaseUrl", "http://admin-panel.test");
        builder.UseSetting("AdminPanel:SigningKey", TestTokens.Key);
        builder.UseSetting("AdminPanel:RevocationChannel", $"test:revoked:{instance}");
        builder.UseSetting("AdminPanel:Resilience:Retry:Delay", "00:00:00.010");
        builder.ConfigureTestServices(services =>
            services.AddHttpClient<AdminPanelAccessClient>().ConfigurePrimaryHttpMessageHandler(() => AdminPanel));
    }

    public HttpClient ClientWith(string? token, string userAgent = "Mozilla/5.0 test")
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        if (token is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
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
