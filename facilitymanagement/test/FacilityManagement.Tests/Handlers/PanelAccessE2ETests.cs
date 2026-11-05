#nullable enable
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FacilityManagement.Contracts.Services.Storage;
using FacilityManagement.Infrastructure.Contexts;
using FacilityManagement.Infrastructure.Seed;
using FacilityManagement.Services.IServices;
using FacilityManagement.Services.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FacilityManagement.Tests.Handlers;

/// <summary>
/// همان ۲۴ سناریوی scripts/Test-PanelAccess.ps1 بدون Identity واقعی: Facility کامل (HTTP، [RequirePermission]، EF روی SQL Server)
/// و سرویس واقعی IdentityAuthorizationService (توکن در هدر Authorization: Bearer)؛ فقط HTTP به Identity با یک Handler جعلی جواب داده می‌شود که دقیقاً قالب
/// Admin.Api/Controllers/InternalAuthorizationController.cs را برمی‌گرداند. کلیدهای هر نقش از ماتریس
/// identityservice/Database/02_panel_access_seed.sql خوانده می‌شود و کاربران همان 02b هستند.
/// </summary>
public class PanelAccessE2ETests : IAsyncLifetime
{
    private const string InternalKey = "e2e-internal-key";
    private readonly string _database = TestSql.NewDatabase();
    private WebApplicationFactory<Program> _factory = null!;
    private FakeIdentityResolve _identity = null!;
    private FacilityPanelSampleIds _ids = null!;
    private int _qard12;

    public async Task InitializeAsync()
    {
        _identity = new FakeIdentityResolve(InternalKey, SeedMatrix.Load());
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:FacilityConnection", _database);
            b.UseSetting("Identity:BaseUrl", "http://identity.test/");
            b.UseSetting("InternalApi:Key", InternalKey);
            b.ConfigureTestServices(s =>
            {
                s.RemoveAll<DbContextOptions<FacilityDBContext>>();
                s.AddDbContext<FacilityDBContext>(o => TestSql.Use(o, _database));
                // سرویس واقعی؛ فقط لایهٔ شبکه جعلی است
                s.AddHttpClient<IIdentityAuthorizationService, IdentityAuthorizationService>().ConfigurePrimaryHttpMessageHandler(() => _identity);
                s.RemoveAll<IFacilityFileStorage>();
                s.AddSingleton<IFacilityFileStorage>(new InMemoryFileStorage());
                s.RemoveAll<TimeProvider>();
                s.AddSingleton<TimeProvider>(new FixedTime(new DateTimeOffset(2026, 10, 12, 6, 0, 0, TimeSpan.Zero)));
            });
        });
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FacilityDBContext>();
        await scope.ServiceProvider.GetRequiredService<FacilityDBContextInitialiser>().InitialiseAsync();
        _ids = await FacilityPanelSampleData.SeedAsync(db, FacilityTestHost.Today, new DateTime(2026, 10, 12, 6, 0, 0, DateTimeKind.Utc));
        _qard12 = await db.SchemePlans.Where(p => p.ContractType == ContractType.QardHasan && p.TermMonths == 12).Select(p => p.Id).FirstAsync();
        _identity.CompanyIds["1"] = _ids.Alfa.ToString();   // 02b: CompanyId '1' = آلفا، '3' = گاما
        _identity.CompanyIds["3"] = _ids.Gamma.ToString();
    }

    public async Task DisposeAsync()
    {
        await using (var scope = _factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<FacilityDBContext>().Database.EnsureDeletedAsync();
        await _factory.DisposeAsync();
    }

    private async Task<(HttpStatusCode Status, JsonElement Data)> Call(string? user, HttpMethod method, string path, object? body = null)
    {
        var client = _factory.CreateClient();
        if (user != null) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user);
        using var request = new HttpRequestMessage(method, path);
        if (body != null) request.Content = JsonContent.Create(body);
        var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        var data = default(JsonElement);
        if (text.StartsWith('{'))
        {
            using var doc = JsonDocument.Parse(text);
            data = doc.RootElement.TryGetProperty("data", out var d) ? d.Clone() : doc.RootElement.Clone();
        }
        return (response.StatusCode, data);
    }

    private static string[] Branches(JsonElement data) =>
        data.GetProperty("page").GetProperty("items").EnumerateArray().Select(i => i.GetProperty("branchCode").GetString()!).Distinct().OrderBy(x => x).ToArray();

    [Theory]
    // داستان، کاربر، متد، مسیر، کد مورد انتظار (همان جدول Test-PanelAccess.ps1)
    [InlineData("US-A1", "admin.test", "GET", "Companies?pageSize=100", 200)]
    [InlineData("US-C1", "digital.test", "GET", "Companies?pageSize=100", 200)]
    [InlineData("matrix", "manager.test", "GET", "Companies", 403)]
    [InlineData("US-E1", "hr.test", "GET", "Companies/{alfa}/Personnel?pageSize=100", 200)]
    [InlineData("criterion 4", "hr.test", "GET", "Companies/{gamma}/Personnel", 404)]
    [InlineData("US-D1", "manager.test", "GET", "ManagerApprovals", 200)]
    [InlineData("personnel 5", "hr.test", "GET", "ManagerApprovals", 403)]
    [InlineData("US-B7", "branch.test", "GET", "CreditApprovals?pageSize=100", 200)]
    [InlineData("process 3", "manager.test", "GET", "CreditApprovals", 403)]
    [InlineData("US-A2", "admin.test", "GET", "BasicInfo/1", 200)]
    [InlineData("US-D7", "manager.test", "GET", "Dashboard", 200)]
    [InlineData("personnel 5", "hr.test", "GET", "Dashboard", 403)]
    [InlineData("US-B9", "branch.test", "GET", "ChangeLogs", 200)]
    [InlineData("matrix", "hr.test", "GET", "ChangeLogs", 403)]
    [InlineData("security", "inactive.test", "GET", "Companies", 401)]
    [InlineData("criterion 5", "noscope.test", "GET", "Companies", 401)]
    [InlineData("criterion 6", "revoked:branch.test", "GET", "Companies", 401)]
    [InlineData("security", null, "GET", "Companies", 401)]
    public async Task Status_matches_the_access_matrix(string story, string? user, string method, string path, int expected)
    {
        var (status, _) = await Call(user, new HttpMethod(method), path.Replace("{alfa}", _ids.Alfa.ToString()).Replace("{gamma}", _ids.Gamma.ToString()));
        Assert.True((int)status == expected, $"{story} {user} {method} {path}: {(int)status} != {expected}");
    }

    [Theory]
    [InlineData("US-A2", "digital.test", "BasicInfo/1")]
    [InlineData("US-C2", "digital.test", "Companies/{alfa}/Balances")]
    public async Task Digital_branch_cannot_write(string story, string user, string path)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user);
        var response = await client.PutAsync(path.Replace("{alfa}", _ids.Alfa.ToString()), new MultipartFormDataContent { { new StringContent("1"), "RowVersion" } });
        Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{story}: {(int)response.StatusCode}");
    }

    [Theory]
    [InlineData("admin.test", "150002,150003")]
    [InlineData("digital.test", "150002,150003")]
    [InlineData("branch.test", "150002")]
    [InlineData("branch2.test", "150003")]
    public async Task Companies_are_filtered_by_branch_scope(string user, string branches)
    {
        var (status, data) = await Call(user, HttpMethod.Get, "Companies?pageSize=100");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(branches, string.Join(',', Branches(data)));
    }

    [Fact]
    public async Task Hr_sees_only_own_company_personnel()
    {
        var (status, data) = await Call("hr.test", HttpMethod.Get, $"Companies/{_ids.Alfa}/Personnel?pageSize=100");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.True(data.GetProperty("totalCount").GetInt32() > 0);
    }

    [Theory]
    [InlineData("US-E5", "hr.test", 200)]
    [InlineData("US-A3", "hr2.test", 403)]    // نقش شخصی: همان منابع انسانی بدون facility.loans.create
    public async Task Loan_preview_follows_personal_role(string story, string user, int expected)
    {
        var (status, _) = await Call(user, HttpMethod.Post, $"Companies/{_ids.Alfa}/LoanRequests/Preview",
            new { planId = _qard12, mode = 1, amount = 50_000_000, items = Array.Empty<object>() });
        Assert.True((int)status == expected, $"{story}: {(int)status} != {expected}");
    }

    [Fact]
    public async Task Facility_sends_the_internal_key_and_wrong_key_means_logged_out()
    {
        await Call("admin.test", HttpMethod.Get, "Companies");
        Assert.True(_identity.Calls > 0);
        Assert.Equal(0, _identity.WrongKeyCalls);

        _identity.ExpectedKey = "other-key";   // Identity با کلید دیگری تنظیم شده ← 401 از Resolve ← کاربر 401
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call("branch2.test", HttpMethod.Get, "Companies")).Status);
        Assert.Equal(1, _identity.WrongKeyCalls);
    }

    /// <summary>کلیدهای هر نقش از ماتریس 02؛ ادمین همهٔ کلیدهای کاتالوگ.</summary>
    private static class SeedMatrix
    {
        public static Dictionary<string, HashSet<string>> Load()
        {
            var root = AppContext.BaseDirectory;
            while (root != null && !File.Exists(Path.Combine(root, "facilitymanagement", "FacilityManagement.sln"))) root = Path.GetDirectoryName(root);
            Assert.NotNull(root);
            var sql = File.ReadAllText(Path.Combine(root, "identityservice", "Database", "02_panel_access_seed.sql"));
            var roles = new Dictionary<string, HashSet<string>>();
            foreach (Match m in Regex.Matches(sql, @"\('(\w+)','((?:facility|admin)\.[a-z.\-]+)'\)"))
            {
                if (!roles.TryGetValue(m.Groups[1].Value, out var keys)) roles[m.Groups[1].Value] = keys = new HashSet<string>();
                keys.Add(m.Groups[2].Value);
            }
            roles["admin"] = Regex.Matches(sql, @"'((?:facility|admin)\.[a-z.\-]+)'").Select(m => m.Groups[1].Value).ToHashSet();
            roles["hr2.test:personal"] = roles["company_hr"].Where(k => k != "facility.loans.create").ToHashSet();   // 02b
            return roles;
        }
    }

    /// <summary>جای Admin.Api: همان پاسخ InternalAuthorizationController برای کاربران 02b.</summary>
    private sealed class FakeIdentityResolve : HttpMessageHandler
    {
        private readonly Dictionary<string, HashSet<string>> roles;

        public FakeIdentityResolve(string expectedKey, Dictionary<string, HashSet<string>> roles)
        {
            ExpectedKey = expectedKey;
            this.roles = roles;
        }

        // نام کاربری ← (نقش، دامنه 0/1/2، شعبه، شرکت)؛ inactive و noscope جواب «توکن نامعتبر» می‌گیرند (مثل PanelAccessProvider)
        private static readonly Dictionary<string, (string Role, byte Scope, string Branch, string? Company)> Users = new()
        {
            ["admin.test"] = ("admin", 0, "150000", null),
            ["digital.test"] = ("digital_branch", 0, "150001", null),
            ["branch.test"] = ("branch_user", 1, "150002", null),
            ["branch2.test"] = ("branch_user", 1, "150003", null),
            ["manager.test"] = ("company_manager", 2, "150002", "1"),
            ["hr.test"] = ("company_hr", 2, "150002", "1"),
            ["manager3.test"] = ("company_manager", 2, "150003", "3"),
            ["hr2.test"] = ("hr2.test:personal", 2, "150002", "1"),
        };

        public string ExpectedKey { get; set; }
        public Dictionary<string, string> CompanyIds { get; } = new Dictionary<string, string>();
        public int Calls { get; private set; }
        public int WrongKeyCalls { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Assert.Equal("/Internal/Authorization/Resolve", request.RequestUri!.AbsolutePath);
            if (!request.Headers.TryGetValues("X-Api-Key", out var key) || key.Single() != ExpectedKey)
            {
                WrongKeyCalls++;
                return Json(HttpStatusCode.Unauthorized, new { isSuccess = false, statusCode = 401, message = "کلید داخلی نامعتبر است.", data = (object?)null });
            }

            var token = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.GetProperty("token").GetString()!;
            if (!Users.TryGetValue(token, out var u))
                return Json(HttpStatusCode.OK, new { isSuccess = false, statusCode = 401, message = "توکن نامعتبر است یا نشست منقضی شده.", data = (object?)null });

            var scopeId = u.Scope switch { 1 => u.Branch, 2 => CompanyIds[u.Company!], _ => null };
            var grants = roles[u.Role].OrderBy(k => k).Select(k => new { key = k, effect = 1, scopeType = u.Scope, scopeId });
            return Json(HttpStatusCode.OK, new
            {
                isSuccess = true,
                statusCode = 200,
                message = "عملیات با موفقیت انجام شد.",
                data = new { panelUserId = token.GetHashCode() & 0xffff, userName = token, fullName = token, userCode = "T", branchCode = u.Branch, branchName = "شعبه " + u.Branch, permissionVersion = 0, grants },
            });
        }

        private static HttpResponseMessage Json(HttpStatusCode status, object body) =>
            new(status) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };
    }
}
