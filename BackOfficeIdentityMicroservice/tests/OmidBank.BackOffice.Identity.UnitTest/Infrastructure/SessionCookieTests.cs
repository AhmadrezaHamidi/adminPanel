using Microsoft.AspNetCore.Http;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Sessions;

namespace OmidBank.BackOffice.Identity.UnitTest.Infrastructure;

/// <summary>Session-based login: the random session id and the CSRF double-submit check.</summary>
public class SessionCookieTests
{
    private readonly RandomSessionIdIssuer _issuer = new();

    [Fact]
    public void Session_ids_are_random_43_char_base64url_and_well_formed()
    {
        var ids = Enumerable.Range(0, 100).Select(_ => _issuer.Issue(TimeSpan.FromHours(8), DateTime.Now).SessionId).ToList();

        ids.Should().OnlyHaveUniqueItems();
        ids.Should().AllSatisfy(id =>
        {
            id.Should().HaveLength(RandomSessionIdIssuer.Length);
            _issuer.IsWellFormed(id).Should().BeTrue();
        });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.abc")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public void Anything_else_is_not_well_formed(string? value) =>
        _issuer.IsWellFormed(value).Should().BeFalse();

    [Fact]
    public void Lifetime_comes_from_the_caller()
    {
        var now = new DateTime(2026, 12, 7, 10, 0, 0);
        _issuer.Issue(TimeSpan.FromHours(8), now).ExpiresAt.Should().Be(now.AddHours(8));
    }

    [Theory]
    [InlineData("GET", null, null, true)]
    [InlineData("HEAD", null, null, true)]
    [InlineData("POST", "abc", "abc", true)]
    [InlineData("PUT", "abc", "abc", true)]
    [InlineData("DELETE", "abc", "abc", true)]
    [InlineData("POST", null, "abc", false)]
    [InlineData("POST", "abc", null, false)]
    [InlineData("POST", "abc", "abd", false)]
    [InlineData("PATCH", "", "", false)]
    public void Csrf_header_must_match_the_csrf_cookie_on_unsafe_methods(string method, string? header, string? cookie, bool allowed)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        if (header is not null)
            context.Request.Headers[PanelSessionCookies.CsrfHeader] = header;
        if (cookie is not null)
            context.Request.Headers.Cookie = $"{PanelSessionCookies.CsrfName}={cookie}";

        PanelSessionCookies.CsrfAllows(context.Request).Should().Be(allowed);
    }

    [Fact]
    public void Login_writes_host_prefixed_strict_cookies_and_only_the_session_one_is_http_only()
    {
        var context = new DefaultHttpContext();

        PanelSessionCookies.Write(context.Response, "session-id");

        var cookies = context.Response.Headers.SetCookie.Select(c => c!.ToLowerInvariant()).ToList();
        cookies.Should().HaveCount(2).And.AllSatisfy(c => c.Should().StartWith("__host-").And.Contain("secure")
            .And.Contain("samesite=strict").And.Contain("path=/").And.NotContain("domain="));
        cookies.Single(c => c.StartsWith(PanelSessionCookies.SessionName.ToLowerInvariant())).Should().Contain("httponly");
        cookies.Single(c => c.StartsWith(PanelSessionCookies.CsrfName.ToLowerInvariant())).Should().NotContain("httponly");
    }

    [Fact]
    public void Login_cookies_are_browser_session_cookies_without_expires_or_max_age()
    {
        var context = new DefaultHttpContext();

        PanelSessionCookies.Write(context.Response, "session-id");

        context.Response.Headers.SetCookie.Select(c => c!.ToLowerInvariant()).Should().HaveCount(2)
            .And.AllSatisfy(c => c.Should().NotContain("expires=").And.NotContain("max-age="));
    }

    [Fact]
    public void Logout_still_expires_both_cookies_in_the_browser()
    {
        var context = new DefaultHttpContext();

        PanelSessionCookies.Clear(context.Response);

        context.Response.Headers.SetCookie.Select(c => c!.ToLowerInvariant()).Should().HaveCount(2)
            .And.AllSatisfy(c => c.Should().Contain("expires=thu, 01 jan 1970"));
    }

    [Fact]
    public void Default_session_lifetime_is_two_hours_and_idle_timeout_is_unchanged()
    {
        var options = new LoginOptions();

        options.SessionLifetime.Should().Be(TimeSpan.FromHours(2));
        options.IdleTimeout.Should().Be(TimeSpan.FromMinutes(15));
    }
}
