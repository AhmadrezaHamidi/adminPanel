using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Admin.Api.DevIdentity;
using FacilityManagement.Common.Authorization;
using FacilityManagement.Infrastructure.Contexts;
using FacilityManagement.Infrastructure.Seed;
using FacilityManagement.Contracts.Services.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FacilityManagement.Tests.Handlers;

/// <summary>JWT توسعهٔ Identity جعلی (HS256): امضا و انقضا.</summary>
public class DevJwtTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 24, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Token_round_trips_the_user_name()
    {
        var token = DevJwt.Create("secret-1", "manager.7", Now, TimeSpan.FromHours(8));
        Assert.Equal(3, token.Split('.').Length);
        Assert.Equal("manager.7", DevJwt.ReadUserName("secret-1", token, Now.AddHours(1)));
    }

    [Fact]
    public void Wrong_secret_tampered_payload_expired_and_garbage_are_rejected()
    {
        var token = DevJwt.Create("secret-1", "admin", Now, TimeSpan.FromHours(8));
        Assert.Null(DevJwt.ReadUserName("another-secret", token, Now));
        Assert.Null(DevJwt.ReadUserName("secret-1", token, Now.AddHours(9)));
        Assert.Null(DevJwt.ReadUserName("secret-1", "not-a-jwt", Now));
        Assert.Null(DevJwt.ReadUserName("secret-1", "", Now));

        var forged = DevJwt.Create("secret-1", "digital", Now, TimeSpan.FromHours(8)).Split('.');
        var tampered = $"{forged[0]}.{DevJwt.Create("secret-1", "admin", Now, TimeSpan.FromHours(8)).Split('.')[1]}.{forged[2]}";
        Assert.Null(DevJwt.ReadUserName("secret-1", tampered, Now));
    }
}

/// <summary>کاربران Identity جعلی از دادهٔ خود پنل: شمارهٔ شرکت و شعبه از panel.Companies می‌آید.</summary>
public class DevUserCatalogTests
{
    private static readonly IReadOnlyList<DevUserCatalog.CompanyRow> Companies = new[]
    {
        new DevUserCatalog.CompanyRow(11, "شرکت آلفا", "150002"),
        new DevUserCatalog.CompanyRow(12, "شرکت بتا", "150002"),
        new DevUserCatalog.CompanyRow(13, "شرکت گاما", "150003"),
    };

    [Fact]
    public void Users_come_from_the_companies_and_branches_of_the_panel()
    {
        var users = DevUserCatalog.Build(Companies);

        var manager = Assert.Single(users, u => u.UserName == "manager.11");
        Assert.Equal((DevRoles.Manager, PanelScopeType.Company, "11", "150002"), (manager.Role, manager.Scope, manager.ScopeId, manager.BranchCode));
        Assert.Equal("13", Assert.Single(users, u => u.UserName == "hr.13").ScopeId);
        Assert.Equal(PanelScopeType.Branch, Assert.Single(users, u => u.UserName == "branch.150003").Scope);
        Assert.Equal(PanelScopeType.Global, Assert.Single(users, u => u.UserName == "admin").Scope);
        Assert.Equal(2, users.Count(u => u.UserName.StartsWith("branch.")));
    }

    [Fact]
    public void Short_login_page_names_point_to_the_company_found_by_name()
    {
        var users = DevUserCatalog.Build(Companies);
        Assert.Equal("11", users.Single(u => u.UserName == "manager").ScopeId);
        Assert.Equal("11", users.Single(u => u.UserName == "hr.alfa").ScopeId);
        Assert.Equal("13", users.Single(u => u.UserName == "manager3").ScopeId);
        Assert.Equal("150002", users.Single(u => u.UserName == "branch").ScopeId);
        Assert.Equal("150003", users.Single(u => u.UserName == "branch2").ScopeId);
        Assert.Equal(users.Count, users.Select(u => u.UserName).Distinct().Count());
    }

    [Fact]
    public void Each_role_gets_its_keys_and_the_manager_cannot_see_companies()
    {
        Assert.True(DevRoles.Keys(DevRoles.Admin).Contains("facility.audit.restore"));
        Assert.False(DevRoles.Keys(DevRoles.Manager).Contains("facility.companies.view"));
        Assert.True(DevRoles.Keys(DevRoles.Manager).Contains("facility.manager-approval.approve"));
        Assert.False(DevRoles.Keys(DevRoles.Hr).Contains("facility.manager-approval.view"));
        Assert.True(DevRoles.Keys(DevRoles.Branch).Contains("facility.credit-approval.stage"));
    }
}

/// <summary>
/// Facility کامل از HTTP با Identity:Mock = true روی SQL Server: ورود (JWT در بدنه)، Panel/Me، Companies با دامنهٔ شعبه و شرکت،
/// بدون Identity واقعی و بدون کوکی. توکن فقط در هدر Authorization: Bearer.
/// </summary>
public class DevIdentityHttpTests : IAsyncLifetime
{
    private readonly string _database = TestSql.NewDatabase();
    private WebApplicationFactory<Program> _factory = null!;
    private FacilityPanelSampleIds _ids = null!;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task InitializeAsync()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:FacilityConnection", _database);
            b.UseSetting("Identity:Mock", "true");
            b.ConfigureTestServices(s =>
            {
                s.RemoveAll<DbContextOptions<FacilityDBContext>>();
                s.AddDbContext<FacilityDBContext>(o => TestSql.Use(o, _database));
                s.RemoveAll<IFacilityFileStorage>();
                s.AddSingleton<IFacilityFileStorage>(new InMemoryFileStorage());
            });
        });
        await using var scope = _factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FacilityDBContextInitialiser>().InitialiseAsync();
        var db = scope.ServiceProvider.GetRequiredService<FacilityDBContext>();
        _ids = await FacilityPanelSampleData.SeedAsync(db, FacilityTestHost.Today, new DateTime(2026, 10, 12, 6, 0, 0, DateTimeKind.Utc));
    }

    public async Task DisposeAsync()
    {
        await using (var scope = _factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<FacilityDBContext>().Database.EnsureDeletedAsync();
        await _factory.DisposeAsync();
    }

    private async Task<string?> Login(string user, string password, string captcha = "1234")
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("Authentication/Login",
            new { username = user, password, captchaToken = "dev-captcha", captchaValue = captcha });
        if (response.StatusCode != HttpStatusCode.OK) return null;
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("data").GetProperty("token").GetString();
    }

    private async Task<(HttpStatusCode Status, JsonElement Data)> Get(string? token, string path)
    {
        var client = _factory.CreateClient();
        if (token != null) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await client.GetAsync(path);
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

    [Fact]
    public async Task Login_checks_captcha_and_password_and_returns_a_jwt_in_the_body()
    {
        Assert.Null(await Login("admin", "admin", captcha: "0000"));
        Assert.Null(await Login("admin", "wrong"));
        Assert.Null(await Login("nobody.here", "nobody.here"));
        var token = await Login("admin", "admin");
        Assert.Equal(3, token!.Split('.').Length);
    }

    [Fact]
    public async Task Requests_need_a_valid_bearer_jwt_and_a_cookie_is_not_enough()
    {
        var token = (await Login("admin", "admin"))!;
        Assert.Equal(HttpStatusCode.Unauthorized, (await Get(null, "Companies")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Get("garbage", "Companies")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Get(token[..^3] + "abc", "Companies")).Status);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cookie", $"token={token}");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("Companies")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Get(token, "Companies")).Status);
    }

    [Fact]
    public async Task Panel_me_returns_keys_and_scope_of_the_user()
    {
        var (status, me) = await Get(await Login("branch.150002", "branch.150002"), "Panel/Me");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("branch.150002", me.GetProperty("userName").GetString());
        Assert.Equal(1, me.GetProperty("scopeType").GetInt32());
        Assert.Equal("150002", me.GetProperty("scopeId").GetString());
        Assert.Contains("facility.companies.view", me.GetProperty("keys").EnumerateArray().Select(k => k.GetString()));

        // the same response is also served as Panel/Profile
        var token = (await Login("branch.150002", "branch.150002"))!;
        var (profileStatus, profile) = await Get(token, "Panel/Profile");
        Assert.Equal(HttpStatusCode.OK, profileStatus);
        Assert.Equal(me.GetRawText(), profile.GetRawText());
        Assert.Equal(HttpStatusCode.Unauthorized, (await Get(null, "Panel/Profile")).Status);
    }

    [Fact]
    public async Task Branch_users_see_only_their_branch_and_admin_sees_all()
    {
        Assert.Equal(new[] { "150002", "150003" }, Branches((await Get(await Login("admin", "admin"), "Companies?pageSize=100")).Data));
        Assert.Equal(new[] { "150002" }, Branches((await Get(await Login("branch.150002", "branch.150002"), "Companies?pageSize=100")).Data));
        Assert.Equal(new[] { "150003" }, Branches((await Get(await Login("branch.150003", "branch.150003"), "Companies?pageSize=100")).Data));
    }

    [Fact]
    public async Task Company_users_get_their_company_number_from_the_panel_data()
    {
        var users = (await Get(await Login("admin", "admin"), "DevIdentity/Users")).Data;
        var byName = users.EnumerateArray().ToDictionary(u => u.GetProperty("userName").GetString()!, u => u.GetProperty("scopeId").GetString());
        Assert.Equal(_ids.Alfa.ToString(), byName[$"manager.{_ids.Alfa}"]);
        Assert.Equal(_ids.Alfa.ToString(), byName["manager"]);
        Assert.Equal(_ids.Gamma.ToString(), byName["manager3"]);

        var manager = (await Login("manager", "manager"))!;
        Assert.Equal(HttpStatusCode.Forbidden, (await Get(manager, "Companies")).Status);                 // مدیر شرکت «مشاهدهٔ شرکت‌ها» ندارد
        Assert.Equal(HttpStatusCode.OK, (await Get(manager, "ManagerApprovals")).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await Get(manager, $"Companies/{_ids.Gamma}/Personnel")).Status);   // شرکت دیگر دیده نمی‌شود

        var hr = (await Login("hr.alfa", "hr.alfa"))!;
        Assert.Equal(HttpStatusCode.OK, (await Get(hr, $"Companies/{_ids.Alfa}/Personnel?pageSize=100")).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await Get(hr, "ManagerApprovals")).Status);
    }
}
