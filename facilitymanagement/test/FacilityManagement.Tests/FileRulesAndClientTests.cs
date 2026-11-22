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
        FacilityManagement.Tests.Handlers.TestData.Pdf(name, size);

    private static string? Letter(byte[] content, string name, string contentType) =>
        FileRules.Validate(FacilityManagement.Tests.Handlers.TestData.File(content, name, contentType), FileRules.LetterExtensions, FileRules.FiveMb, true);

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

    [Fact]
    public void Content_type_must_match_extension()   // پنتست FILE-01
    {
        var pdf = FacilityManagement.Tests.Handlers.TestData.PdfBytes();
        Assert.Null(Letter(pdf, "a.pdf", "application/pdf"));
        Assert.Null(Letter(pdf, "a.pdf", "Application/PDF; charset=binary"));
        Assert.Contains("همخوانی ندارد", Letter(pdf, "a.pdf", "text/html"));
        Assert.Contains("همخوانی ندارد", Letter(pdf, "a.pdf", "application/octet-stream"));
        Assert.Contains("همخوانی ندارد", Letter(pdf, "a.pdf", ""));
    }

    [Fact]
    public void Content_must_match_file_type()   // پنتست FILE-04
    {
        var jpg = new byte[2048];
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }.CopyTo(jpg, 0);
        Assert.Null(Letter(jpg, "a.jpg", "image/jpeg"));
        Assert.Contains("همخوانی ندارد", Letter(jpg, "a.pdf", "application/pdf"));

        var html = System.Text.Encoding.ASCII.GetBytes("<html><script>alert(1)</script></html>" + new string(' ', 2048));
        Assert.Contains("همخوانی ندارد", Letter(html, "a.pdf", "application/pdf"));

        var noEof = FacilityManagement.Tests.Handlers.TestData.PdfBytes()[..^8];
        Assert.Contains("ساختار", Letter(noEof, "a.pdf", "application/pdf"));

        var script = FacilityManagement.Tests.Handlers.TestData.PdfBytes(body: "1 0 obj << /OpenAction << /S /JavaScript /JS (app.alert(1)) >> >> endobj");
        Assert.Contains("محتوای فعال", Letter(script, "a.pdf", "application/pdf"));

        // کلمهٔ فعال روی مرز تکه‌های ۶۴ کیلوبایتی هم پیدا شود
        var big = FacilityManagement.Tests.Handlers.TestData.PdfBytes(200_000);
        System.Text.Encoding.ASCII.GetBytes("/Launch").CopyTo(big, 64 * 1024 - 3);
        Assert.Contains("محتوای فعال", Letter(big, "a.pdf", "application/pdf"));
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
