using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.AdminPanel.Client;
using OmidBank.ResourceSample.Api.Reports;

namespace OmidBank.ResourceSample.Tests;

public class TokenValidationTests
{
    private static readonly string[] Read = [ReportEndpoints.ReadKey];

    [Fact]
    public async Task No_token_is_401_and_AdminPanel_is_not_called()
    {
        using var app = new SampleApp(new FakeAdminPanel());
        var response = await app.ClientWith(null).GetAsync("api/v1/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, app.AdminPanel.Calls);
    }

    [Theory]
    [InlineData("wrong-key")]
    [InlineData("wrong-issuer")]
    [InlineData("expired")]
    [InlineData("garbage")]
    public async Task Bad_token_is_rejected_locally_without_calling_AdminPanel(string kind)
    {
        var user = Guid.NewGuid();
        var token = kind switch
        {
            "wrong-key" => TestTokens.Issue(user, key: "another-key-that-is-long-enough-0123456789"),
            "wrong-issuer" => TestTokens.Issue(user, issuer: "Someone.Else"),
            "expired" => TestTokens.Issue(user, TimeSpan.FromMinutes(-5)),
            _ => "not.a.jwt"
        };
        var fake = new FakeAdminPanel();
        fake.Allow(token, Access.Of(user, keys: Read));
        using var app = new SampleApp(fake);

        var response = await app.ClientWith(token).GetAsync("api/v1/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, fake.Calls);
    }

    [Fact]
    public async Task Valid_token_is_resolved_once_then_served_from_cache()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeAdminPanel();
        fake.Allow(token, Access.Of(user, keys: Read));
        using var app = new SampleApp(fake);
        var client = app.ClientWith(token);

        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("api/v1/reports/branches")).StatusCode);

        Assert.Equal(1, fake.Calls);
        Assert.Equal("Mozilla/5.0 test", fake.LastClientUserAgent);
    }

    [Fact]
    public async Task Concurrent_requests_with_one_token_call_AdminPanel_once()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeAdminPanel();
        fake.Allow(token, Access.Of(user, keys: Read));
        using var app = new SampleApp(fake);
        var client = app.ClientWith(token);

        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => client.GetAsync("api/v1/me")));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(1, fake.Calls);
    }

    [Fact]
    public async Task Another_browser_with_the_same_token_is_checked_again()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeAdminPanel();
        fake.Allow(token, Access.Of(user, keys: Read));
        using var app = new SampleApp(fake);

        await app.ClientWith(token, "Browser-A").GetAsync("api/v1/me");
        await app.ClientWith(token, "Browser-B").GetAsync("api/v1/me");

        Assert.Equal(2, fake.Calls);
        Assert.Equal("Browser-B", fake.LastClientUserAgent);
    }

    [Fact]
    public async Task Ended_session_is_401_and_the_denial_is_cached()
    {
        var token = TestTokens.Issue(Guid.NewGuid());
        var fake = new FakeAdminPanel();
        fake.Deny(token);
        using var app = new SampleApp(fake);
        var client = app.ClientWith(token);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("api/v1/me")).StatusCode);
        Assert.Equal(1, fake.Calls);
    }

    [Fact]
    public async Task Token_of_another_user_in_AdminPanel_answer_is_rejected()
    {
        var token = TestTokens.Issue(Guid.NewGuid());
        var fake = new FakeAdminPanel();
        fake.Allow(token, Access.Of(Guid.NewGuid(), keys: Read));
        using var app = new SampleApp(fake);

        Assert.Equal(HttpStatusCode.Unauthorized, (await app.ClientWith(token).GetAsync("api/v1/me")).StatusCode);
    }

    [Fact]
    public async Task AdminPanel_down_is_503_not_cached_and_recovers()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeAdminPanel { FailWith = HttpStatusCode.InternalServerError };
        fake.Allow(token, Access.Of(user, keys: Read));
        using var app = new SampleApp(fake);
        var client = app.ClientWith(token);

        var down = await client.GetAsync("api/v1/me");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, down.StatusCode);
        Assert.True(down.Headers.Contains("Retry-After"));
        Assert.Equal(3, fake.Calls); // 1 + 2 retry

        fake.FailWith = null;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("api/v1/me")).StatusCode);
    }

    [Fact]
    public async Task Token_in_cookie_works_like_bearer()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeAdminPanel();
        fake.Allow(token, Access.Of(user));
        using var app = new SampleApp(fake);
        var client = app.ClientWith(null);
        client.DefaultRequestHeaders.Add("Cookie", $"AdminPanel.Token={token}");

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("api/v1/me")).StatusCode);
    }

    [Fact]
    public async Task Numeric_enum_from_AdminPanel_is_read()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeAdminPanel();
        fake.AllowRaw(token, new
        {
            userId = user, sessionId = Guid.NewGuid(), userName = "branch.user", scopeType = 1, scopeId = "1002",
            keys = Read, mustChangePassword = false
        });
        using var app = new SampleApp(fake);

        var rows = await app.ClientWith(token).GetFromJsonAsync<List<BranchSummary>>("api/v1/reports/branches");

        Assert.Equal("1002", Assert.Single(rows!).BranchCode);
    }

    [Fact]
    public async Task Revocation_message_clears_the_user_cache()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeAdminPanel();
        fake.Allow(token, Access.Of(user));
        using var app = new SampleApp(fake);
        var client = app.ClientWith(token);
        await client.GetAsync("api/v1/me");

        fake.Deny(token);
        await app.Services.GetRequiredService<PanelAccessCache>().ForgetUserAsync(user);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("api/v1/me")).StatusCode);
        Assert.Equal(2, fake.Calls);
    }
}
