// ─────────────────────────────────────────────────────────────────────────────
// فقط برای اجرای محلی این ریپو (جزو تحویلی نیست): پیاده‌سازی توسعهٔ سرویس‌هایی که در پروژهٔ اصلی وجود دارند
// (Redis، JWT، UnitOfWork، UserRepository، کپچا، خروج) + ساخت دیتابیس Identity و کاربران نمونه.
// دیتابیس: جداول از مدل EF، بعد همان اسکریپت‌های Database/02 تا 06 (پس اسکریپت‌ها روی SQL Server واقعی اجرا می‌شوند).
// ─────────────────────────────────────────────────────────────────────────────
using System.Collections.Concurrent;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Handler.Admin;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using IdentityService.Domain.Models;
using IdentityService.Domain.Models.User;
using IdentityService.Infrastructure.DBContext;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Cache;
using OmidBank.Common.JwtHelper;
using static OmidBank.Common.Enums;

namespace Admin.Api.Development;

public static class AdminDevelopmentHost
{
    /// <summary>ConnectionStrings:Identity لازم است. Program فقط در Development صدا می‌زند.</summary>
    public static IServiceCollection AddAdminDevelopmentHost(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Identity")
                         ?? throw new InvalidOperationException("ConnectionStrings:Identity تنظیم نشده است.");
        services.AddDbContext<ApplicationDBContext>(o => o.UseSqlServer(connection));
        services.AddScoped<IUnitOfWork, DbContextUnitOfWork>();
        services.AddSingleton<IRedisCacheManager, MemoryRedisCacheManager>();
        services.AddSingleton<IJwtService>(new DevJwtService(configuration["Jwt:DevKey"] ?? "dev-only-signing-key-change-me"));
        services.AddScoped(sp => DevRepositories.Users(sp.GetRequiredService<ApplicationDBContext>()));
        services.AddScoped(_ => DevRepositories.ActiveTokens());
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(typeof(LoginHandler).Assembly, typeof(AdminDevelopmentHost).Assembly));
        return services;
    }

    /// <summary>
    /// دیتابیس خالی ← جداول از مدل EF، منوهای ۹ تب، اسکریپت‌های Database/02..06 به ترتیب، و ۷ کاربر نمونهٔ فرانت
    /// (رمز هر کاربر = نام کاربری). اگر کاربر admin وجود دارد، کاری نمی‌کند.
    /// </summary>
    public static async Task InitializeAdminDevelopmentDatabaseAsync(this IServiceProvider services, string databaseFolder, IReadOnlyDictionary<string, string> companyIds)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDBContext>();
        var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminDevDatabase");
        var created = await db.Database.EnsureCreatedAsync();
        // دیتابیس‌های توسعهٔ قدیمی‌تر Person را با stub حداقلی ساخته‌اند؛ ستون‌های Person واقعی (base inventory) اضافه می‌شوند
        await db.Database.ExecuteSqlRawAsync(@"
            IF COL_LENGTH('dbo.Person', 'NationalCode') IS NULL ALTER TABLE dbo.Person ADD NationalCode NVARCHAR(10) NULL;
            IF COL_LENGTH('dbo.Person', 'NationalCardSeries') IS NULL ALTER TABLE dbo.Person ADD NationalCardSeries NVARCHAR(50) NOT NULL CONSTRAINT DF_Person_NationalCardSeries DEFAULT ('');
            IF COL_LENGTH('dbo.Person', 'BirthDate') IS NULL ALTER TABLE dbo.Person ADD BirthDate DATETIME2 NULL;
            IF COL_LENGTH('dbo.Person', 'IsVerified') IS NULL ALTER TABLE dbo.Person ADD IsVerified BIT NULL;");
        if (!created && await db.Set<PanelUserEntity>().AnyAsync(u => u.UserName == "admin")) return;

        if (!await db.Set<PanelMenuEntity>().AnyAsync())
        {
            string[][] menus =
            [
                ["اطلاعات پایه طرح", "/basic-info"], ["مدیریت شرکت‌ها", "/companies"], ["پرسنل شرکت", "/personnel"],
                ["تخصیص وام", "/loan-allocation"], ["تأیید مدیر شرکت", "/manager-approval"], ["تأیید اعتبارات", "/credit-approval"],
                ["داشبورد مدیریتی", "/dashboard"], ["مدیریت کاربران", "/user-management"], ["گزارش تغییرات", "/change-log"],
            ];
            foreach (var m in menus)
                db.Add(new PanelMenuEntity { Title = m[0], Url = m[1], IsRootMenu = true, IsActive = true });
            await db.SaveChangesAsync();
        }

        foreach (var file in new[] { "02_modifications.sql", "03_new_tables.sql", "04_seed_permissions.sql", "05_seed_facility_permissions.sql", "06_panel_user_branch.sql" })
        {
            var sql = await File.ReadAllTextAsync(Path.Combine(databaseFolder, file));
            await using var connection = new SqlConnection(db.Database.GetConnectionString());
            await connection.OpenAsync();
            foreach (var batch in System.Text.RegularExpressions.Regex.Split(sql, @"^\s*GO\b.*$", System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(batch)) continue;
                await using var command = new SqlCommand(batch, connection) { CommandTimeout = 120 };
                await command.ExecuteNonQueryAsync();
            }
            log.LogInformation("اسکریپت {File} اجرا شد", file);
        }

        await SeedUsersAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), companyIds);
        log.LogInformation("کاربران نمونه ساخته شدند (رمز = نام کاربری)");
    }

    /// <summary>همان کاربران بک‌اند شبیه‌سازی‌شدهٔ فرانت (frontend/src/mock/state.ts).</summary>
    private static async Task SeedUsersAsync(ApplicationDBContext db, IPasswordHasher hasher, IReadOnlyDictionary<string, string> companyIds)
    {
        var now = DateTime.UtcNow;
        var roles = await db.Set<RoleEntity>().ToDictionaryAsync(r => r.Title);
        (string User, string FullName, string Code, string Branch, string BranchName, string Role, AccessScope Scope)[] users =
        [
            ("admin", "مدیر سامانه", "001", "150000", "ستاد مرکزی", "admin", AccessScope.Global),
            ("digital", "کارشناس شعبهٔ دیجیتال", "002", "150001", "شعبهٔ دیجیتال", "digital_branch", AccessScope.Global),
            ("branch", "کارشناس شعبه بازار", "399", "150002", "شعبه بازار تهران", "branch_user", AccessScope.ForBranch("150002")),
            ("branch2", "کارشناس شعبه ونک", "402", "150003", "شعبه ونک", "branch_user", AccessScope.ForBranch("150003")),
            ("manager", "مدیر شرکت آلفا", "501", "150002", "شعبه بازار تهران", "company_manager", AccessScope.ForCompany(companyIds["Alfa"])),
            ("hr.alfa", "منابع انسانی آلفا", "502", "150002", "شعبه بازار تهران", "company_hr", AccessScope.ForCompany(companyIds["Alfa"])),
            ("manager3", "مدیر شرکت گاما", "503", "150003", "شعبه ونک", "company_manager", AccessScope.ForCompany(companyIds["Gamma"])),
        ];
        foreach (var u in users)
        {
            var parts = u.FullName.Split(' ', 2);
            var person = new PersonEntity { FirstName = parts[0], LastName = parts.ElementAtOrDefault(1), MobileNumber = "0912000" + u.Code.PadLeft(4, '0'), NationalCardSeries = string.Empty, CreationTime = now };
            db.Add(person);
            await db.SaveChangesAsync();
            var user = PanelUserEntity.Create(person.Id, u.User, hasher.Hash(u.User), u.FullName, u.Code, null, 0, now);
            user.SetBranch(u.Branch, u.BranchName, 0, now);
            user.AssignRole(roles[u.Role], u.Scope, 0, now);
            db.Add(user);
            await db.SaveChangesAsync();
        }
    }
}

public sealed class DbContextUnitOfWork(ApplicationDBContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}

/// <summary>Redis پروژه در حافظه (یک نمونهٔ برنامه).</summary>
public sealed class MemoryRedisCacheManager : IRedisCacheManager
{
    private readonly ConcurrentDictionary<string, (string Value, DateTime Expires)> _items = new();

    public string Read(string key) =>
        _items.TryGetValue(key, out var item) && item.Expires > DateTime.UtcNow ? item.Value : null;

    public void Write(string key, string value, ECacheTime time) =>
        _items[key] = (value, DateTime.UtcNow + time switch { ECacheTime.FiveMinutes => TimeSpan.FromMinutes(5), ECacheTime.OneHour => TimeSpan.FromHours(1), _ => TimeSpan.FromDays(1) });

    public void Remove(string key) => _items.TryRemove(key, out _);
}

/// <summary>توکن ساده با امضای HMAC (جای JwtService پروژه).</summary>
public sealed class DevJwtService(string key) : IJwtService
{
    private readonly byte[] _key = Encoding.UTF8.GetBytes(key);

    public string GenerateAsync(int id, string userName, string roleIds, string roleTitles, string menus)
    {
        var payload = Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(new { id, userName, exp = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeSeconds(), n = Guid.NewGuid() }));
        return payload + "." + Sign(payload);
    }

    public (bool, string, TokenClaims) ValidateToken(string token)
    {
        var parts = token?.Split('.');
        if (parts is not { Length: 2 } || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Sign(parts[0])), Encoding.UTF8.GetBytes(parts[1])))
            return (false, null, null);
        using var doc = JsonDocument.Parse(Convert.FromBase64String(parts[0]));
        if (doc.RootElement.GetProperty("exp").GetInt64() < DateTimeOffset.UtcNow.ToUnixTimeSeconds()) return (false, null, null);
        return (true, null, new TokenClaims { UserId = doc.RootElement.GetProperty("id").GetInt32() });
    }

    private string Sign(string payload) => Convert.ToHexString(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(payload)));
}

/// <summary>
/// IUserRepository (حدود ۶۰ متد) و IActiveTokenRepository (حدود ۲۵ متد) پروژهٔ اصلی بزرگ‌اند؛ در توسعه فقط متدهایی که
/// پنل صدا می‌زند پیاده شده‌اند و بقیه NotSupportedException می‌دهند.
/// </summary>
public static class DevRepositories
{
    public static IUserRepository Users(ApplicationDBContext db) => DevRepositoryProxy.Create<IUserRepository>(new()
    {
        [nameof(IUserRepository.CheckPanelUserByUserNameAsync)] = args => CheckPanelUserByUserNameAsync(db, (string)args[0], (CancellationToken)args[1]),
    });

    public static IActiveTokenRepository ActiveTokens() => DevRepositoryProxy.Create<IActiveTokenRepository>(new()
    {
        [nameof(IActiveTokenRepository.InsertTokenAsync)] = _ => Task.CompletedTask,
        [nameof(IActiveTokenRepository.DeActiveTokenAsync)] = _ => Task.CompletedTask,
    });

    /// <summary>هم‌شکل SP واقعی GetPanelUserByUserName: UserModel با رمز هش‌شده و موبایل Person.</summary>
    private static async Task<UserModel> CheckPanelUserByUserNameAsync(ApplicationDBContext db, string userName, CancellationToken cancellationToken)
    {
        var name = userName?.Trim().ToLowerInvariant();
        var user = await db.Set<PanelUserEntity>().Include(u => u.Person).FirstOrDefaultAsync(u => u.UserName == name, cancellationToken);
        return user == null ? null : new UserModel { Id = user.Id, UserName = user.UserName, Password = user.PasswordHash, MobileNumber = user.Person?.MobileNumber };
    }
}

public class DevRepositoryProxy : DispatchProxy
{
    private Dictionary<string, Func<object[], object>> _methods = new();

    public static T Create<T>(Dictionary<string, Func<object[], object>> methods) where T : class
    {
        var proxy = Create<T, DevRepositoryProxy>();
        ((DevRepositoryProxy)(object)proxy)._methods = methods;
        return proxy;
    }

    protected override object Invoke(MethodInfo targetMethod, object[] args) =>
        targetMethod != null && _methods.TryGetValue(targetMethod.Name, out var method)
            ? method(args)
            : throw new NotSupportedException($"{targetMethod?.DeclaringType?.Name}.{targetMethod?.Name} در میزبان توسعهٔ این ریپو پیاده نشده است.");
}

/// <summary>کپچای توسعه: چهار رقم در یک SVG (پروژهٔ اصلی Handler خودش را دارد).</summary>
public sealed class DevGenerateCaptchaHandler(IRedisCacheManager cache) : IRequestHandler<GenerateCaptchaQuery, BaseMessageResponse<object>>
{
    public Task<BaseMessageResponse<object>> Handle(GenerateCaptchaQuery request, CancellationToken cancellationToken)
    {
        var token = Guid.NewGuid();
        var value = RandomNumberGenerator.GetInt32(1000, 10000).ToString();
        cache.Write(string.Format(CacheKey.AdminCaptcha, token), value, ECacheTime.FiveMinutes);
        var svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"120\" height=\"40\"><rect width=\"120\" height=\"40\" fill=\"#eef\"/><text x=\"20\" y=\"28\" font-size=\"22\" font-family=\"monospace\" fill=\"#1C4A73\">{value}</text></svg>";
        return Task.FromResult(MessageResponse.GenerateMessageResponse<object>(EResponseStatusCode.DoneSuccessfully,
            new { token, image = "data:image/svg+xml;utf8," + Uri.EscapeDataString(svg), devValue = value }));
    }
}

public sealed class DevLogoutHandler(IPanelSessionStore sessions, IHttpContextAccessor http) : IRequestHandler<LogoutQuery, BaseMessageResponse<object>>
{
    public Task<BaseMessageResponse<object>> Handle(LogoutQuery request, CancellationToken cancellationToken)
    {
        var token = request.Token ?? http.HttpContext?.Request.Cookies[OmidBank.Common.Cookie.CookieKey.Token];
        if (!string.IsNullOrEmpty(token)) sessions.Revoke(token);
        http.HttpContext?.Response.Cookies.Delete(OmidBank.Common.Cookie.CookieKey.Token);
        return Task.FromResult(MessageResponse.GenerateMessageResponse<object>(EResponseStatusCode.DoneSuccessfully, true));
    }
}
