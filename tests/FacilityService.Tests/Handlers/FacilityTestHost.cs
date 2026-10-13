#nullable enable
using FacilityService.Application.AdminPanel;
using FacilityService.Application.AdminPanel.Data;
using FacilityService.Application.Authorization;
using FacilityService.Infrastructure.AdminPanel;
using MediatR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Tests.Handlers;

/// <summary>
/// میزبان تست Handlerها: SQLite در حافظه با همان مدل EF، MediatR واقعی با FacilityExceptionBehavior و
/// همان دادهٔ نمونهٔ بک‌اند شبیه‌سازی‌شدهٔ فرانت (frontend/src/mock/state.ts) تا هر دو یک رفتار را تست کنند.
/// «امروز» = ۱۴۰۵/۰۷/۲۰ (2026-10-12) مثل تست‌های فرانت.
/// با متغیر محیطی FACILITY_TEST_SQLSERVER (رشتهٔ اتصال به master) همین تست‌ها روی SQL Server واقعی اجرا می‌شوند؛
/// هر میزبان یک دیتابیس موقت می‌سازد و در پایان حذف می‌کند.
/// </summary>
public sealed class FacilityTestHost : IAsyncDisposable
{
    public static readonly DateOnly Today = new(2026, 10, 12);

    private readonly SqliteConnection? _connection;
    private readonly string? _sqlServer;

    /// <summary>رشتهٔ اتصال SQL Server برای اجرای تست‌ها روی دیتابیس واقعی؛ null یعنی SQLite.</summary>
    public static string? SqlServerMaster => Environment.GetEnvironmentVariable("FACILITY_TEST_SQLSERVER");
    private readonly ServiceProvider _provider;
    public FixedTime Time { get; } = new(new DateTimeOffset(2026, 10, 12, 6, 0, 0, TimeSpan.Zero));
    public InMemoryFileStorage Files { get; } = new();

    public long Alfa { get; private set; }
    public long Beta { get; private set; }
    public long Gamma { get; private set; }

    /// <summary>پرسنل نمونه به نام.</summary>
    public Dictionary<string, long> People { get; } = [];

    private FacilityTestHost()
    {
        if (SqlServerMaster is { } master)
            _sqlServer = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(master) { InitialCatalog = "FacilityTest_" + Guid.NewGuid().ToString("N")[..12] }.ConnectionString;
        else
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();
        }
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFacilityPanelApplication();
        services.AddSingleton<TimeProvider>(Time);
        services.AddDbContext<FacilityPanelDbContext>(o =>
        {
            if (_sqlServer != null) o.UseSqlServer(_sqlServer, FacilityPanelModel.SqlServer);
            else o.UseSqlite(_connection!);
        });
        services.AddScoped<IFacilityPanelDbContext>(sp => sp.GetRequiredService<FacilityPanelDbContext>());
        services.AddSingleton<IFacilityFileStorage>(Files);
        services.AddScoped<TestCurrentUser>();
        services.AddScoped<IFacilityCurrentUser>(sp => sp.GetRequiredService<TestCurrentUser>());
        _provider = services.BuildServiceProvider();
    }

    public static async Task<FacilityTestHost> CreateAsync(bool seedCompanies = true)
    {
        var host = new FacilityTestHost();
        await using var scope = host._provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FacilityPanelDbContext>();
        // SQL Server: همان Migrationهای تولید (جداول + دادهٔ اولیه)؛ SQLite: ساخت از مدل + همان دادهٔ اولیه
        await scope.ServiceProvider.MigrateFacilityPanelDatabaseAsync();
        if (seedCompanies) await host.SeedCompaniesAsync(db);
        return host;
    }

    // ── کاربران نمونه (همان ماتریس پیش‌فرض فایل ۰۵) ──

    public static readonly string[] AdminKeys = typeof(K).GetFields().Select(f => (string)f.GetValue(null)!).ToArray();

    public static readonly Dictionary<string, string[]> RoleKeys = new()
    {
        ["admin"] = AdminKeys,
        ["digital"] =
        [
            K.CompaniesView, K.CompaniesDocumentsView, K.PersonnelView, K.LoansView, K.LoansCreditView, K.ManagerApprovalView,
            K.CreditApprovalView, K.DigitalApprovalDecide, K.DashboardView, K.DashboardExport, K.AuditView, K.AuditExport,
        ],
        ["branch"] =
        [
            K.CompaniesView, K.CompaniesCreate, K.CompaniesEdit, K.CompaniesBalanceEdit, K.CompaniesDocumentsView, K.CompaniesDocumentsUpload,
            K.CompaniesContractCancel, K.LoansView, K.LoansCreditView, K.CreditApprovalView, K.CreditApprovalApprove, K.CreditApprovalReject,
            K.CreditApprovalStage, K.DigitalApprovalDecide, K.DashboardView, K.DashboardExport, K.AuditView, K.AuditExport,
        ],
        ["manager"] =
        [
            K.PersonnelView, K.PersonnelCreate, K.PersonnelEdit, K.PersonnelDelete, K.PersonnelUpload, K.PersonnelApprove, K.LoansView,
            K.LoansCreditView, K.LoansCreate, K.LoansMembersEdit, K.LoansCancel, K.ManagerApprovalView, K.ManagerApprovalApprove,
            K.ManagerApprovalReject, K.DashboardView, K.DashboardExport, K.AuditView, K.AuditExport,
        ],
        ["hr"] =
        [
            K.PersonnelView, K.PersonnelCreate, K.PersonnelEdit, K.PersonnelDelete, K.PersonnelUpload, K.LoansView, K.LoansCreditView,
            K.LoansCreate, K.LoansMembersEdit,
        ],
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

    public FacilityPanelUser User(string userName, params PanelGrant[] extra)
    {
        var (role, scope, scopeId, branch, id) = Profile(userName);
        var grants = RoleKeys[role].Select(k => new PanelGrant(k, PanelPermissionEffect.Allow, scope, scopeId)).Concat(extra).ToList();
        return new FacilityPanelUser(id, userName, $"کاربر {userName}", $"U{id}", branch, $"شعبه {branch}", 1, new PanelPermissions(grants));
    }

    /// <summary>ارسال درخواست به‌نام یک کاربر (هر بار Scope و DbContext جدید، مثل یک درخواست HTTP).</summary>
    public async Task<TResponse> As<TResponse>(string userName, IRequest<TResponse> request) => await As(User(userName), request);

    public async Task<TResponse> As<TResponse>(FacilityPanelUser user, IRequest<TResponse> request)
    {
        await using var scope = _provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TestCurrentUser>().Value = user;
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request);
    }

    public async Task<T> Db<T>(Func<FacilityPanelDbContext, Task<T>> query)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<FacilityPanelDbContext>());
    }

    public Task<int> PlanIdAsync(ContractType type, decimal rate, int term) =>
        Db(db => db.SchemePlans.Where(p => p.ContractType == type && p.Rate == rate && p.TermMonths == term).Select(p => p.Id).SingleAsync());

    public Task<int> ReasonIdAsync(ReasonType type) => Db(db => db.Reasons.Where(r => r.Type == type).OrderBy(r => r.Id).Select(r => r.Id).FirstAsync());

    // ── دادهٔ نمونه ──

    private async Task SeedCompaniesAsync(FacilityPanelDbContext db)
    {
        var now = Time.GetUtcNow().UtcDateTime;
        var settings = await db.SchemeSettings.Include(s => s.Plans).SingleAsync();
        var qard12 = settings.Plans.Single(p => p.ContractType == ContractType.QardHasan && p.TermMonths == 12).Id;
        var murabaha12 = settings.Plans.Single(p => p.ContractType == ContractType.Murabaha && p.TermMonths == 12 && p.Rate == 5).Id;
        var branchUser = new Registrar(3, "کارشناس شعبه بازار", "399", "شعبه بازار تهران", "150002");
        var branch2User = new Registrar(4, "کارشناس شعبه ونک", "402", "شعبه ونک", "150003");
        var hr = new Registrar(6, "منابع انسانی آلفا", "502", "شعبه بازار تهران", "150002");
        var manager = new Registrar(5, "مدیر شرکت آلفا", "501", "شعبه بازار تهران", "150002");

        // قرارداد ۳ ماه پیش؛ روز افتتاح آلفا و بتا = روز امروز ← «مجاز»، گاما روز دیگر ← «روز انتقال نیست»
        var contract = Jalali.AddMonths(Today, -3);
        var (cy, cm, cd) = Jalali.Of(contract);
        var otherDay = Jalali.ToDate(cy, cm, cd % 28 + 1);
        var months = Jalali.ContractMonths(contract);

        Company NewCompany(string name, string nid, string branch, DateOnly opening, Registrar by, int[] plans, bool sepah, long[] averages)
        {
            var c = Company.Create(settings.SchemeId, nid, branch,
                new CompanyData(name, $"NM-{nid[..3]}", $"0100{nid[..6]}", contract, opening, sepah, plans), settings.MaxPlansPerCompany, by, now, null);
            c.SetBalances(averages.Select((a, i) => (months[i], (long?)a)).ToList(), by, now);
            db.Companies.Add(c);
            return c;
        }

        var alfa = NewCompany("شرکت آلفا", "10101010101", "150002", contract, branchUser, [qard12, murabaha12], true, [5_000_000_000, 6_000_000_000, 7_000_000_000]);
        var beta = NewCompany("شرکت بتا", "20202020202", "150002", contract, branchUser, [qard12], false, [1_000_000_000]);
        var gamma = NewCompany("شرکت گاما", "30303030303", "150003", otherDay, branch2User, [qard12], true, [3_000_000_000, 3_000_000_000]);
        await db.SaveChangesAsync();
        (Alfa, Beta, Gamma) = (alfa.Id, beta.Id, gamma.Id);

        var n = 100;
        Personnel Person(Company c, string name, string code, PersonnelStatus status, int priority, Registrar by)
        {
            n++;
            var p = Personnel.Create(c.Id, new PersonnelData(name, $"00{n}12345", $"0912{n}0000", code, new DateOnly(2023, 4, 10), priority).Normalize(Today), by, now);
            if (status != PersonnelStatus.PendingManager) p.TryDecide(status == PersonnelStatus.Approved, status == PersonnelStatus.Rejected ? "اطلاعات نادرست" : null, null, manager, now);
            db.Personnel.Add(p);
            People[name] = 0;
            return p;
        }
        var list = new[]
        {
            Person(alfa, "علی محمدی", "P101", PersonnelStatus.Approved, 1, hr),
            Person(alfa, "زهرا احمدی", "P102", PersonnelStatus.Approved, 2, hr),
            Person(alfa, "رضا کریمی", "P103", PersonnelStatus.Approved, 3, hr),
            Person(alfa, "مریم حسینی", "P104", PersonnelStatus.Approved, 4, hr),
            Person(alfa, "حسین رضایی", "P105", PersonnelStatus.PendingManager, 5, hr),
            Person(alfa, "نرگس موسوی", "P106", PersonnelStatus.Rejected, 6, hr),
            Person(gamma, "امیر نوری", "G201", PersonnelStatus.Approved, 1, branch2User),
            Person(gamma, "سارا جعفری", "G202", PersonnelStatus.Approved, 2, branch2User),
        };
        await db.SaveChangesAsync();
        foreach (var p in list) People[p.FullName] = p.Id;

        // درخواست‌ها: علی در انتظار مدیر؛ زهرا و امیر در انتظار اعتبارات
        LoanBatch Batch(Company c, Personnel p, long amount, bool managerApproved)
        {
            var b = new LoanBatch(c.Id, c.BranchCode, qard12, AllocationMode.Single, Today, null, hr, now);
            var r = b.Add(p.Id, amount, 1, hr, now);
            if (managerApproved) r.TryDecide(ApprovalStage.Manager, true, false, null, null, manager, now);
            db.LoanBatches.Add(b);
            return b;
        }
        Batch(alfa, list[0], 50_000_000, false);
        Batch(alfa, list[1], 40_000_000, true);
        Batch(gamma, list[6], 30_000_000, true);
        await db.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_sqlServer != null)
        {
            await using var scope = _provider.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<FacilityPanelDbContext>().Database.EnsureDeletedAsync();
        }
        await _provider.DisposeAsync();
        if (_connection != null) await _connection.DisposeAsync();
    }
}

public sealed class TestCurrentUser : IFacilityCurrentUser
{
    public FacilityPanelUser Value { get; set; } = null!;
}

public sealed class FixedTime(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}

public sealed class InMemoryFileStorage : IFacilityFileStorage
{
    private readonly Dictionary<string, byte[]> _files = [];

    public int Count => _files.Count;

    public Task<string> PutAsync(string fileName, string contentType, byte[] content, CancellationToken ct)
    {
        var key = Guid.NewGuid().ToString("N");
        _files[key] = content;
        return Task.FromResult(key);
    }

    public Task<byte[]?> GetAsync(string storageKey, CancellationToken ct) => Task.FromResult(_files.GetValueOrDefault(storageKey));
}
