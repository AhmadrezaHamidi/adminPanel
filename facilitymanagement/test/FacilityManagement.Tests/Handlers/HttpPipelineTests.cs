#nullable enable
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FacilityManagement.Contracts.Services.Storage;
using FacilityManagement.Infrastructure.Contexts;
using FacilityManagement.Infrastructure.Seed;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OmidBank.Common.Authorization;

namespace FacilityManagement.Tests.Handlers;

/// <summary>
/// از HTTP تا دیتابیس (میزبان Admin.Api): کنترلرهای واقعی، [RequirePermission]، Model Binding (JSON و multipart)، MediatR و EF روی SQL Server.
/// Identity با یک IPanelAccessProvider جعلی جایگزین شده (توکن هدر Bearer = نام کاربر). جریان: ثبت شرکت ← میانگین ← معرفی پرسنل ← تأیید ← درخواست وام ← تأیید مدیر.
/// </summary>
public class HttpPipelineTests : IAsyncLifetime
{
    private readonly string _database = TestSql.NewDatabase();
    private WebApplicationFactory<Program> _factory = null!;
    private readonly FakeIdentity _identity = new FakeIdentity();
    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    public async Task InitializeAsync()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:FacilityConnection", _database);
            b.ConfigureTestServices(s =>
            {
                s.RemoveAll<DbContextOptions<FacilityDBContext>>();
                s.AddDbContext<FacilityDBContext>(o => TestSql.Use(o, _database));
                s.RemoveAll<IPanelAccessProvider>();
                s.AddSingleton<IPanelAccessProvider>(_identity);
                s.RemoveAll<IFacilityFileStorage>();
                s.AddSingleton<IFacilityFileStorage>(new InMemoryFileStorage());
                s.RemoveAll<TimeProvider>();
                s.AddSingleton<TimeProvider>(new FixedTime(new DateTimeOffset(2026, 10, 12, 6, 0, 0, TimeSpan.Zero)));
            });
        });
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FacilityDBContext>();
        await scope.ServiceProvider.GetRequiredService<FacilityDBContextInitialiser>().InitialiseAsync();
    }

    public async Task DisposeAsync()
    {
        await using (var scope = _factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<FacilityDBContext>().Database.EnsureDeletedAsync();
        await _factory.DisposeAsync();
    }

    private HttpClient As(string token)
    {
        var c = _factory.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Data(HttpResponseMessage r, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == expected, $"{(int)r.StatusCode}: {body}");
        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.TryGetProperty("data", out var d) ? d.Clone() : doc.RootElement.Clone();
    }

    [Fact]
    public async Task Company_to_loan_flow_over_http_with_permission_filter()
    {
        _identity.Add("admin", "admin", PanelScopeType.Global, null, "150000");
        _identity.Add("branch", "branch", PanelScopeType.Branch, "150002", "150002");

        // بدون توکن ← 401؛ کلید ندارد ← 403 (قبل از Handler)
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("Companies")).StatusCode);
        _identity.Add("nobody", "hr", PanelScopeType.Company, "999", "1");
        Assert.Equal(HttpStatusCode.Forbidden, (await As("nobody").GetAsync("Companies")).StatusCode);

        // ثبت شرکت با فرم multipart و فایل تفاهم‌نامه
        var plans = (await Data(await As("branch").GetAsync("BasicInfo/1/Plans"))).GetProperty("plans");
        var qard12 = plans.EnumerateArray().First(p => p.GetProperty("contractType").GetInt32() == 1 && p.GetProperty("termMonths").GetInt32() == 12).GetProperty("id").GetInt32();
        var contract = Jalali.AddMonths(FacilityTestHost.Today, -3);
        var form = new MultipartFormDataContent
        {
            { new StringContent("1"), "SchemeId" },
            { new StringContent("شرکت آلفا"), "Name" },
            { new StringContent("10101010101"), "NationalId" },
            { new StringContent("NM-101"), "AgreementNumber" },
            { new StringContent("0100123456"), "AccountNumber" },
            { new StringContent(contract.ToString("yyyy-MM-dd")), "ContractDate" },
            { new StringContent(contract.ToString("yyyy-MM-dd")), "AccountOpeningDate" },
            { new StringContent("true"), "SalaryFromSepah" },
            { new StringContent(qard12.ToString()), "PlanIds" },
            { new ByteArrayContent(TestData.PdfBytes()) { Headers = { ContentType = new MediaTypeHeaderValue("application/pdf") } }, "agreementFile", "agreement.pdf" },
        };
        var company = await Data(await As("branch").PostAsync("Companies", form));
        var companyId = company.GetProperty("id").GetInt64();
        Assert.Equal("150002", company.GetProperty("branchCode").GetString());
        Assert.Equal("agreement.pdf", company.GetProperty("agreementFile").GetProperty("fileName").GetString());

        // اعتبارسنجی DataAnnotations در کنترلر (دلیل و توضیح لغو خالی) ← 400 قبل از Handler
        var emptyCancel = await As("branch").PostAsync($"Companies/{companyId}/Cancel", new MultipartFormDataContent { { new StringContent("x"), "Description" } });
        Assert.True(emptyCancel.StatusCode == HttpStatusCode.BadRequest, await emptyCancel.Content.ReadAsStringAsync());

        // میانگین موجودی
        var balances = await Data(await As("branch").GetAsync($"Companies/{companyId}/Balances"));
        var month = balances.GetProperty("months")[0].GetProperty("month").GetString();
        // میانگین و مستندش در یک درخواست multipart (فایل IFormFile)
        var documentType = (await Data(await As("branch").GetAsync($"BasicInfo/Reasons?type={(int)ReasonType.DocumentType}")))[0].GetProperty("id").GetInt32();
        await Data(await As("branch").PutAsync($"Companies/{companyId}/Balances", new MultipartFormDataContent
        {
            { new StringContent(balances.GetProperty("rowVersion").GetString()!), "RowVersion" },
            { new StringContent(month!), "Months[0].Month" },
            { new StringContent("5000000000"), "Months[0].AverageBalance" },
            { new StringContent(documentType.ToString()), "DocumentTypeId" },
            { new ByteArrayContent(TestData.PdfBytes()) { Headers = { ContentType = new MediaTypeHeaderValue("application/pdf") } }, "files", "bank.pdf" },
        }));

        // نقش‌های شرکت حالا که Id شرکت معلوم است
        _identity.Add("hr", "hr", PanelScopeType.Company, companyId.ToString(), "150002");
        _identity.Add("manager", "manager", PanelScopeType.Company, companyId.ToString(), "150002");
        Assert.Equal(HttpStatusCode.NotFound, (await As("hr").GetAsync($"Companies/{companyId + 1}/Credit")).StatusCode);

        var person = await Data(await As("hr").PostAsJsonAsync($"Companies/{companyId}/Personnel", new
        {
            fullName = "علی محمدی", nationalCode = "0012345679", mobile = "09121234567", personnelCode = "P1", hireDate = "2023-04-10", priority = 1,
        }));
        var personId = person.GetProperty("id").GetInt64();
        Assert.Equal(2, person.GetProperty("status").GetInt32());   // مستقیم فعال؛ چرخهٔ تأیید ندارد

        var credit = await Data(await As("hr").GetAsync($"Companies/{companyId}/Credit"));
        Assert.Equal(3, credit.GetProperty("banner").GetProperty("status").GetInt32());
        Assert.Equal(440_000_000, credit.GetProperty("plans")[0].GetProperty("createdCredit").GetInt64()); // ۸٪ × ۱٫۱ × ۵ میلیارد

        var batch = await Data(await As("hr").PostAsJsonAsync($"Companies/{companyId}/LoanRequests", new
        {
            planId = qard12, baseDate = FacilityTestHost.Today.ToString("yyyy-MM-dd"), mode = 1, amount = 100_000_000, items = new[] { new { personnelId = personId } },
        }));
        var requestId = batch.GetProperty("requests")[0].GetProperty("id").GetInt64();

        // تأیید/رد به کلید متفاوت نیاز دارد: منابع انسانی ← 403
        MultipartFormDataContent Decision(long id) => new MultipartFormDataContent { { new StringContent(id.ToString()), "RequestIds" }, { new StringContent("1"), "Decision" } };
        Assert.Equal(HttpStatusCode.Forbidden, (await As("hr").PostAsync("ManagerApprovals/Decisions", Decision(requestId))).StatusCode);
        var decision = await Data(await As("manager").PostAsync("ManagerApprovals/Decisions", Decision(requestId)));
        Assert.Equal(1, decision.GetProperty("processed").GetInt32());

        // تصمیم اعتبارات با فرم و پیوست
        var creditForm = new MultipartFormDataContent
        {
            { new StringContent(requestId.ToString()), "RequestIds" },
            { new StringContent("1"), "Decision" },
            { new ByteArrayContent(TestData.PdfBytes()) { Headers = { ContentType = new MediaTypeHeaderValue("application/pdf") } }, "attachment", "approval.pdf" },
        };
        var creditDecision = await Data(await As("branch").PostAsync("CreditApprovals/Decisions", creditForm));
        Assert.Equal(1, creditDecision.GetProperty("processed").GetInt32());

        var details = await Data(await As("admin").GetAsync($"LoanRequests/{requestId}"));
        Assert.Equal(7, details.GetProperty("summary").GetProperty("status").GetInt32());
        Assert.Equal("approval.pdf", details.GetProperty("documents")[0].GetProperty("fileName").GetString());

        // قاعدهٔ کسب‌وکار ← 400 با پیام فارسی از FacilityExceptionBehavior (مانده ۳۴۰ میلیون است)
        var over = await As("hr").PostAsJsonAsync($"Companies/{companyId}/LoanRequests", new
        {
            planId = qard12, baseDate = FacilityTestHost.Today.ToString("yyyy-MM-dd"), mode = 1, amount = 400_000_000, items = new[] { new { personnelId = personId } },
        });
        Assert.Equal(HttpStatusCode.BadRequest, over.StatusCode);
        Assert.Contains("بیشتر از اعتبار", await over.Content.ReadAsStringAsync());

        // خروجی‌ها و دانلودها خود فایل‌اند (نه JSON لینک)، با Content-Type و نام فایل در Content-Disposition
        var export = await As("branch").GetAsync("Dashboard/Exports/LoanRequests");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", export.Content.Headers.ContentType?.MediaType);
        Assert.True((await export.Content.ReadAsByteArrayAsync()).Length > 0);
        var agreement = await As("branch").GetAsync($"Companies/{companyId}/AgreementFile");
        Assert.Equal(HttpStatusCode.OK, agreement.StatusCode);
        Assert.Equal("agreement.pdf", agreement.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
    }

    [Fact]
    public async Task Errors_have_one_persian_shape_and_identity_outage_is_503()
    {
        _identity.Add("manager", "manager", PanelScopeType.Company, "1", "150002");

        // ورودی نامعتبر (ModelState) ← 400 با statusCode/message فارسی و فهرست فیلدها، نه ProblemDetails انگلیسی
        var invalid = await As("manager").PostAsync("ManagerApprovals/Decisions", new MultipartFormDataContent { { new StringContent("1"), "Decision" } });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var body = JsonDocument.Parse(await invalid.Content.ReadAsStringAsync()).RootElement;
        Assert.False(body.GetProperty("isSuccess").GetBoolean());
        Assert.StartsWith("اطلاعات ورودی معتبر نیست", body.GetProperty("message").GetString());
        Assert.True(body.GetProperty("errors").TryGetProperty("requestIds", out _));

        // Identity در دسترس نیست ← 503 با پیام فارسی (fail-closed)
        _identity.Down = true;
        var down = await As("manager").GetAsync("Companies");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, down.StatusCode);
        Assert.Contains("سرویس احراز هویت در دسترس نیست", await down.Content.ReadAsStringAsync());
    }

    /// <summary>به‌جای IdentityAuthorizationService: توکن هدر Authorization: Bearer = نام کاربر؛ Down ← HttpRequestException (503).</summary>
    private sealed class FakeIdentity : IPanelAccessProvider
    {
        private readonly Dictionary<string, PanelAccess> _users = new Dictionary<string, PanelAccess>();

        public bool Down { get; set; }

        public void Add(string token, string role, PanelScopeType scope, string? scopeId, string branch) =>
            _users[token] = FacilityTestHost.Access(_users.Count + 1, token, branch, scope, scopeId, FacilityTestHost.RoleKeys[role]);

        public string? ReadToken(HttpContext httpContext)
        {
            var header = httpContext.Request.Headers.Authorization.ToString();
            return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header.Substring(7) : null;
        }

        public Task<PanelAccess?> GetByTokenAsync(string token, CancellationToken cancellationToken) =>
            Down ? throw new HttpRequestException("identity down") : Task.FromResult(_users.TryGetValue(token, out var a) ? a : null);
    }
}
