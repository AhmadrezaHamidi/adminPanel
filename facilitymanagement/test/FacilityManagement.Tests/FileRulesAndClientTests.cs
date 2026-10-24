using System.Net;
using System.Text;
using FacilityManagement.Application.Authorization;
using FacilityManagement.Services.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace FacilityManagement.Tests;

public class FileRulesTests
{
    private static Microsoft.AspNetCore.Http.IFormFile File(string name, int size) =>
        FacilityManagement.Tests.Handlers.TestData.File(new byte[size], name, "application/octet-stream");

    [Fact]
    public void Validates_extension_size_and_required()
    {
        Assert.Null(FileRules.Validate(File("a.PDF", 2048), FileRules.LetterExtensions, FileRules.FiveMb, true));
        Assert.NotNull(FileRules.Validate(File("a.exe", 2048), FileRules.LetterExtensions, FileRules.FiveMb, true));
        Assert.NotNull(FileRules.Validate(File("a.pdf", 10), FileRules.LetterExtensions, FileRules.FiveMb, true));
        Assert.NotNull(FileRules.Validate(File("a.pdf", (int)FileRules.FiveMb + 1), FileRules.LetterExtensions, FileRules.FiveMb, true));
        Assert.NotNull(FileRules.Validate(null, FileRules.LetterExtensions, FileRules.FiveMb, true));
        Assert.Null(FileRules.Validate(null, FileRules.LetterExtensions, FileRules.FiveMb, false));
    }
}

/// <summary>IdentityAuthorizationService: پاسخ Resolve ِ Identity ← PanelAccess (کش با هش توکن).</summary>
public class IdentityAuthorizationServiceTests
{
    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

        public FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
        {
            _respond = respond;
        }

        public int Calls;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(_respond(request));
        }
    }

    private static (IdentityAuthorizationService Client, FakeHandler Handler) Create(HttpStatusCode status, string json)
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://identity/") };
        var client = new IdentityAuthorizationService(http, new MemoryCache(new MemoryCacheOptions()),
            new ConfigurationBuilder().Build(), NullLogger<IdentityAuthorizationService>.Instance);
        return (client, handler);
    }

    private const string Ok = """
        {"isSuccess":true,"statusCode":0,"message":"ok","data":{"panelUserId":7,"userName":"branch1","fullName":"کارشناس","userCode":"399",
         "branchCode":"150002","branchName":"شعبه بازار","permissionVersion":4,
         "grants":[{"key":"facility.companies.view","effect":1,"scopeType":1,"scopeId":"150002"}]}}
        """;

    [Fact]
    public async Task Maps_identity_response_and_caches_by_token()
    {
        var (client, handler) = Create(HttpStatusCode.OK, Ok);

        var access = await client.GetByTokenAsync("tok", default);
        await client.GetByTokenAsync("tok", default);
        var user = FacilityPanelUser.From(access!);

        Assert.Equal(7, user.PanelUserId);
        Assert.Equal("شعبه بازار", user.BranchName);
        Assert.True(user.Permissions.Can(FacilityPermissionKeys.CompaniesView, FacilityResource.OfCompany("150002", "1")));
        Assert.False(user.Permissions.Can(FacilityPermissionKeys.CompaniesView, FacilityResource.OfCompany("150003", "1")));
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public void Token_is_read_only_from_the_bearer_header_never_from_a_cookie()
    {
        var (client, _) = Create(HttpStatusCode.OK, Ok);

        var cookieOnly = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        cookieOnly.Request.Headers.Cookie = "token=cookie-jwt";
        Assert.Null(client.ReadToken(cookieOnly));

        var bearer = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        bearer.Request.Headers.Authorization = "Bearer header-jwt";
        bearer.Request.Headers.Cookie = "token=cookie-jwt";
        Assert.Equal("header-jwt", client.ReadToken(bearer));

        var other = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        other.Request.Headers.Authorization = "Basic abc";
        Assert.Null(client.ReadToken(other));
    }

    [Fact]
    public async Task Unauthorized_or_failed_body_returns_null()
    {
        Assert.Null(await Create(HttpStatusCode.Unauthorized, "{}").Client.GetByTokenAsync("tok", default));
        Assert.Null(await Create(HttpStatusCode.OK, """{"isSuccess":false,"message":"SessionRevoked"}""").Client.GetByTokenAsync("tok", default));
    }

    [Fact]
    public async Task Identity_down_throws_so_the_filter_returns_503()
    {
        var handler = new FakeHandler(_ => throw new HttpRequestException("down"));
        var client = new IdentityAuthorizationService(new HttpClient(handler) { BaseAddress = new Uri("http://identity/") },
            new MemoryCache(new MemoryCacheOptions()), new ConfigurationBuilder().Build(), NullLogger<IdentityAuthorizationService>.Instance);
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetByTokenAsync("tok", default));
    }
}
