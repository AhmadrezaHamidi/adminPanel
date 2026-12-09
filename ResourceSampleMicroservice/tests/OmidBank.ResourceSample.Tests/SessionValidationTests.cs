using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.BackOffice.Identity.Client;
using OmidBank.ResourceSample.Api.Reports;

namespace OmidBank.ResourceSample.Tests;

public class SessionValidationTests
{
    private static readonly string[] Read = [ReportEndpoints.ReadKey];

    [Fact]
    public async Task No_token_is_401_and_BackOfficeIdentity_is_not_called()
    {
        using var app = new SampleApp(new FakeBackOfficeIdentity());
        var response = await app.ClientWith(null).GetAsync("api/v1/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, app.BackOfficeIdentity.Calls);
    }

    [Theory]
    [InlineData("not.a.session")]
    [InlineData("eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.c2lnbmF0dXJl")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    public async Task Malformed_session_id_is_rejected_locally_without_calling_BackOfficeIdentity(string token)
    {
        var user = Guid.NewGuid();
        var fake = new FakeBackOfficeIdentity();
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
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, Access.Of(user, keys: Read));
        using var app = new SampleApp(fake);
        var client = app.ClientWith(token);

        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("api/v1/reports/branches")).StatusCode);

        Assert.Equal(1, fake.Calls);
        Assert.Equal("Mozilla/5.0 test", fake.LastClientUserAgent);
    }

    [Fact]
    public async Task Concurrent_requests_with_one_token_call_BackOfficeIdentity_once()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeBackOfficeIdentity();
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
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, Access.Of(user, keys: Read));
        using var app = new SampleApp(fake);

        await app.ClientWith(token, "Browser-A").GetAsync("api/v1/me");
        await app.ClientWith(token, "Browser-B").GetAsync("api/v1/me");

        Assert.Equal(2, fake.Calls);
        Assert.Equal("Browser-B", fake.LastClientUserAgent);
    }

    [Fact]
    public async Task Cached_access_is_not_used_after_the_session_absolute_end()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, Access.Of(user, keys: Read) with { SessionExpiresInSeconds = 1 });
        using var app = new SampleApp(fake);
        var client = app.ClientWith(token);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("api/v1/me")).StatusCode);
        Assert.Equal(1, fake.Calls);

        // BackOfficeIdentity now refuses the expired session; the cache (30 s) must not keep answering for it.
        fake.Deny(token);
        await Task.Delay(TimeSpan.FromSeconds(1.2));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("api/v1/me")).StatusCode);
        Assert.Equal(2, fake.Calls);
    }

    [Fact]
    public async Task Ended_session_is_401_and_the_denial_is_cached()
    {
        var token = TestTokens.Issue(Guid.NewGuid());
        var fake = new FakeBackOfficeIdentity();
        fake.Deny(token);
        using var app = new SampleApp(fake);
        var client = app.ClientWith(token);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("api/v1/me")).StatusCode);
        Assert.Equal(1, fake.Calls);
    }

    [Fact]
    public async Task BackOfficeIdentity_down_is_503_not_cached_and_recovers()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeBackOfficeIdentity { FailWith = HttpStatusCode.InternalServerError };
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
    public async Task Bearer_header_is_ignored_session_cookie_only()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, Access.Of(user));
        using var app = new SampleApp(fake);
        var client = app.ClientWith(null);
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("api/v1/me")).StatusCode);
        Assert.Equal(0, fake.Calls);
    }

    [Fact]
    public async Task Session_cookie_alone_is_forwarded_to_BackOfficeIdentity()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, Access.Of(user));
        using var app = new SampleApp(fake);

        Assert.Equal(HttpStatusCode.OK, (await app.ClientWith(token).GetAsync("api/v1/me")).StatusCode);
        Assert.Equal($"{TestTokens.CookieName}={token}", fake.LastCookie);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("wrong-value")]
    public async Task Post_without_the_matching_csrf_header_is_403_and_BackOfficeIdentity_is_not_called(string? header)
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, Access.Of(user, keys: Read));
        using var app = new SampleApp(fake);

        var response = await app.ClientWith(token, csrfHeader: header).PostAsync("api/v1/reports/branches/refresh", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fake.Calls);
    }

    [Fact]
    public async Task Post_with_the_matching_csrf_header_reaches_the_permission_check()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, Access.Of(user, keys: Read));
        using var app = new SampleApp(fake);

        var response = await app.ClientWith(token).PostAsync("api/v1/reports/branches/refresh", null);

        Assert.Equal(1, fake.Calls);
        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Numeric_enum_from_BackOfficeIdentity_is_read()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeBackOfficeIdentity();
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
        var fake = new FakeBackOfficeIdentity();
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
