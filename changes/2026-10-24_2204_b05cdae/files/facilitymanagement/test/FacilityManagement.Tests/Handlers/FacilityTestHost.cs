#nullable enable
using FacilityManagement.Application;
using FacilityManagement.Application.Authorization;
using FacilityManagement.Contracts.Services.Storage;
using FacilityManagement.Infrastructure.Contexts;
using FacilityManagement.Infrastructure.Seed;
using FacilityManagement.IoC;
using FacilityManagement.Common.Authorization;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Tests.Handlers;

/// <summary>
/// میزبان تست Handlerها: SQL Server واقعی (دیتابیس موقت با همان Migrationهای تولید)، MediatR واقعی با FacilityExceptionBehavior و
/// همان دادهٔ نمونهٔ بک‌اند شبیه‌سازی‌شدهٔ فرانت (frontend/src/mock/state.ts) تا هر دو یک رفتار را تست کنند.
/// «امروز» = ۱۴۰۵/۰۷/۲۰ (2026-10-12) مثل تست‌های فرانت.
/// رشتهٔ اتصال به master با متغیر محیطی FACILITY_TEST_SQLSERVER عوض می‌شود (پیش‌فرض: .\SQLEXPRESS)؛
/// هر میزبان یک دیتابیس موقت می‌سازد و در پایان حذف می‌کند.
/// </summary>
public sealed class FacilityTestHost : IAsyncDisposable
{
    public static readonly DateOnly Today = new(2026, 10, 12);

    private readonly string _sqlServer = TestSql.NewDatabase();
    private readonly ServiceProvider _provider;
    public FixedTime Time { get; } = new FixedTime(new DateTimeOffset(2026, 10, 12, 6, 0, 0, TimeSpan.Zero));
    public InMemoryFileStorage Files { get; } = new();

    public long Alfa { get; private set; }
    public long Beta { get; private set; }
    public long Gamma { get; private set; }

    /// <summary>پرسنل نمونه به نام.</summary>
    public Dictionary<string, long> People { get; } = new Dictionary<string, long>();

    private FacilityTestHost()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        // همان ثبت Admin.Api: Application ← DbContext ← Repositoryها (Scrutor)
        services.AddApplicationService();
        services.AddSingleton<TimeProvider>(Time);
        services.AddDbContext<FacilityDBContext>(o => TestSql.Use(o, _sqlServer));
        services.AddScoped<FacilityDBContextInitialiser>();
        DependencyContainer.RegisterServices(services);
        services.AddSingleton<IFacilityFileStorage>(Files);
        services.AddScoped<TestCurrentUser>();
        services.AddScoped<IFacilityCurrentUser>(sp => sp.GetRequiredService<TestCurrentUser>());
        _provider = services.BuildServiceProvider();
    }

    public static async Task<FacilityTestHost> CreateAsync(bool seedCompanies = true)
    {
        var host = new FacilityTestHost();
        await using var scope = host._provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FacilityDBContext>();
        // همان Migrationهای تولید (جداول + دادهٔ اولیه)
        await scope.ServiceProvider.GetRequiredService<FacilityDBContextInitialiser>().InitialiseAsync();
        if (seedCompanies) await host.SeedCompaniesAsync(db);
        return host;
    }

    // ── کاربران نمونه (همان ماتریس پیش‌فرض فایل ۰۵) ──

    public static readonly string[] AdminKeys = typeof(K).GetFields().Select(f => (string)f.GetValue(null)!).ToArray();

    public static readonly Dictionary<string, string[]> RoleKeys = new()
    {
        ["admin"] = AdminKeys,
        ["digital"] =
        new[]
        {
            K.CompaniesView, K.CompaniesDocumentsView, K.PersonnelView, K.LoansView, K.LoansCreditView, K.ManagerApprovalView,
            K.CreditApprovalView, K.DashboardView, K.DashboardExport, K.AuditView, K.AuditExport,
        },
        ["branch"] =
        new[]
        {
            K.CompaniesView, K.CompaniesCreate, K.CompaniesEdit, K.CompaniesBalanceEdit, K.CompaniesDocumentsView, K.CompaniesDocumentsUpload,
            K.CompaniesContractCancel, K.LoansView, K.LoansCreditView, K.CreditApprovalView, K.CreditApprovalApprove, K.CreditApprovalReject,
            K.CreditApprovalStage, K.DashboardView, K.DashboardExport, K.AuditView, K.AuditExport,
        },
        ["manager"] =
        new[]
        {
            K.PersonnelView, K.PersonnelCreate, K.PersonnelEdit, K.PersonnelDelete, K.PersonnelUpload, K.LoansView,
            K.LoansCreditView, K.LoansCreate, K.LoansMembersEdit, K.LoansCancel, K.ManagerApprovalView, K.ManagerApprovalApprove,
            K.ManagerApprovalReject, K.DashboardView, K.DashboardExport, K.AuditView, K.AuditExport,
        },
        ["hr"] =
        new[]
        {
            K.PersonnelView, K.PersonnelCreate, K.PersonnelEdit, K.PersonnelDelete, K.PersonnelUpload, K.LoansView, K.LoansCreditView,
            K.LoansCreate, K.LoansMembersEdit,
        },
    };

    /// <summary>نام کاربری ← (نقش، دامنه، شناسهٔ دامنه، شعبهٔ کاربر)</summary>
    private (string Role, PanelScopeType Scope, string? ScopeId, string Branch, int Id) Profile(string userName) => userName switch
    {
        "admin" => ("admin", PanelScopeType.Global, null, "150000", 1),
        "digital" => ("digital", PanelScopeType.Global, null, "150001", 2),
        "branch" => ("branch", PanelScopeType.Branch, "150002", "150002", 3),
        "branch2" => ("branch", PanelScopeType.Branch, "150003", "150003", 4),
        "manager" => ("manager", PanelScopeType.Company, Alfa.ToString(), "150002", 5),
        "hr.alfa" => ("hr", PanelScopeType.Company, Alfa.ToString(), "150002", 6),
        "manager3" => ("manager", PanelScopeType.Company, Gamma.ToString(), "150003", 7),
        _ => throw new ArgumentException(userName),
    };

    /// <summary>کاربر نمونه مثل خروجی Resolve ِ Identity (PanelAccess)؛ removeKeys برای کاربری با نقش ناقص.</summary>
    public FacilityPanelUser User(string userName, params string[] removeKeys)
    {
        var (role, scope, scopeId, branch, id) = Profile(userName);
        return FacilityPanelUser.From(Access(id, userName, branch, scope, scopeId, RoleKeys[role].Except(removeKeys)));
    }

    public static PanelAccess Access(int id, string userName, string branch, PanelScopeType scope, string? scopeId, IEnumerable<string> keys) =>
        new PanelAccess(id, userName, $"کاربر {userName}", $"U{id}", branch, $"شعبه {branch}", scope, scopeId, new HashSet<string>(keys));

    /// <summary>ارسال درخواست به‌نام یک کاربر (هر بار Scope و DbContext جدید، مثل یک درخواست HTTP).</summary>
    public async Task<TResponse> As<TResponse>(string userName, IRequest<TResponse> request) => await As(User(userName), request);

    public async Task<TResponse> As<TResponse>(FacilityPanelUser user, IRequest<TResponse> request)
    {
        await using var scope = _provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TestCurrentUser>().Value = user;
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request);
    }

    public async Task<T> Db<T>(Func<FacilityDBContext, Task<T>> query)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<FacilityDBContext>());
    }

    /// <summary>یک Scope جدید (مثل یک درخواست HTTP) برای تست‌هایی که Rules و UnitOfWork را مستقیم صدا می‌زنند.</summary>
    public async Task<T> Scoped<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    public Task<int> PlanIdAsync(ContractType type, decimal rate, int term) =>
        Db(db => db.SchemePlans.Where(p => p.ContractType == type && p.Rate == rate && p.TermMonths == term).Select(p => p.Id).SingleAsync());

    public Task<int> ReasonIdAsync(ReasonType type) => Db(db => db.Reasons.Where(r => r.Type == type).OrderBy(r => r.Id).Select(r => r.Id).FirstAsync());

    // ── دادهٔ نمونه ──

    private async Task SeedCompaniesAsync(FacilityDBContext db)
    {
        // همان دادهٔ نمونهٔ اجرای محلی (FacilityPanelSampleData)
        var ids = await FacilityPanelSampleData.SeedAsync(db, Today, Time.GetUtcNow().UtcDateTime);
        (Alfa, Beta, Gamma) = (ids.Alfa, ids.Beta, ids.Gamma);
        foreach (var (name, id) in ids.People) People[name] = id;
    }

    public async ValueTask DisposeAsync()
    {
        await using (var scope = _provider.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<FacilityDBContext>().Database.EnsureDeletedAsync();
        await _provider.DisposeAsync();
    }
}

public sealed class TestCurrentUser : IFacilityCurrentUser
{
    public FacilityPanelUser Value { get; set; } = null!;
}

public sealed class FixedTime : TimeProvider
{
    public FixedTime(DateTimeOffset now)
    {
        Now = now;
    }

    public DateTimeOffset Now { get; set; }
    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>ذخیره‌ساز حافظه‌ای تست. لینک دانلود «memory://{key}» است تا تست محتوای همان فایل را بخواند.</summary>
public sealed class InMemoryFileStorage : IFacilityFileStorage
{
    private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>();

    /// <summary>فقط فایل‌های بارگذاری‌شده (خروجی‌های پوشهٔ exports شمرده نمی‌شوند).</summary>
    public int Count => _files.Keys.Count(k => !k.StartsWith("exports/", StringComparison.Ordinal));

    public async Task<string> PutAsync(string fileName, string contentType, Stream content, long size, CancellationToken ct, string? folder = null)
    {
        var key = (string.IsNullOrEmpty(folder) ? "" : folder + "/") + Guid.NewGuid().ToString("N");
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        Assert.Equal(size, buffer.Length);
        _files[key] = buffer.ToArray();
        return key;
    }

    public Task<string?> GetDownloadUrlAsync(string storageKey, string fileName, string contentType, TimeSpan expiry, CancellationToken ct) =>
        Task.FromResult(_files.ContainsKey(storageKey) ? "memory://" + storageKey : null);

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct) =>
        Task.FromResult<Stream?>(_files.TryGetValue(storageKey, out var c) ? new MemoryStream(c, writable: false) : null);

    public byte[] ContentOf(string url) => _files[url["memory://".Length..]];
}

/// <summary>اتصال تست‌ها به SQL Server محلی؛ هر نمونه دیتابیس موقت خودش را دارد (حذف در Dispose).</summary>
public static class TestSql
{
    /// <summary>اتصال به master؛ با FACILITY_TEST_SQLSERVER عوض می‌شود.</summary>
    public static string Master => Environment.GetEnvironmentVariable("FACILITY_TEST_SQLSERVER")
        ?? @"Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;TrustServerCertificate=True";

    public static string NewDatabase() =>
        new SqlConnectionStringBuilder(Master) { InitialCatalog = "FacilityTest_" + Guid.NewGuid().ToString("N")[..12] }.ConnectionString;

    /// <summary>همان تنظیمات تولید + CommandTimeout بلندتر برای SQL Express کند.</summary>
    public static void Use(DbContextOptionsBuilder options, string connection) =>
        options.UseSqlServer(connection, sql => { FacilityPanelModel.SqlServer(sql); sql.CommandTimeout(180); });
}