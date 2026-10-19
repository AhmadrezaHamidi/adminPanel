// ─────────────────────────────────────────────────────────────────────────────
// فقط برای اجرای محلی این ریپو (جزو تحویلی نیست): پیاده‌سازی توسعهٔ سرویس‌هایی که در پروژهٔ اصلی وجود دارند
// (Redis، JWT، UnitOfWork، UserRepository، کپچا، خروج) + ساخت دیتابیس Identity و کاربران نمونه.
// دیتابیس: جدول‌های پنل همان‌طور که در Base هستند (Database/00 همین پوشه)، بعد همان اسکریپت‌های تحویلی 01b تا 05.
// ─────────────────────────────────────────────────────────────────────────────
using System.Collections.Concurrent;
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
using IdentityService.Infrastructure.Contexts;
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
        services.AddScoped<IUserRepository, DevUserRepository>();
        services.AddScoped<IActiveTokenRepository, NoActiveTokenRepository>();
        services.AddScoped<IdentityService.Domain.Services.UserManagementPanel.IPanelAccessControlRepository,
            IdentityService.Infrastructure.Repositories.UserManagementPanel.PanelAccessControlRepository>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(typeof(LoginHandler).Assembly, typeof(AdminDevelopmentHost).Assembly));
        return services;
    }

    /// <summary>
    /// دیتابیس توسعه، همان مسیر دیتابیس واقعی:
    ///   ۱. اگر نیست ساخته می‌شود و جدول‌های پنل «همان‌طور که در Base هستند» (tools/PanelBuildCheck/Database/00) با
    ///      داده‌ای شبیه پروژهٔ فعلی (00b: نُه تب، منوی مشتریان، نقش SuperAdmin) پر می‌شود.
    ///   ۲. اسکریپت‌های تحویلی identityservice/Database/01b..05 به ترتیب اجرا می‌شوند (همان که روی دیتابیس شما اجرا می‌شود).
    ///   ۳. هفت کاربر نمونهٔ فرانت، بعد دادهٔ تست بیشتر (08b: ۱۱ کاربر، نقش و گروه، دسترسی جدا، لاگ امنیتی). رمز هر کاربر = نام کاربری.
    /// اگر کاربر admin وجود دارد فقط 08b (اگر هنوز اجرا نشده) اجرا می‌شود.
    /// </summary>
    public static async Task InitializeAdminDevelopmentDatabaseAsync(this IServiceProvider services, string databaseFolder, IReadOnlyDictionary<string, string> companyIds)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDBContext>();
        var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminDevDatabase");
        var connectionString = db.Database.GetConnectionString()!;

        if (!await DatabaseExistsAsync(connectionString))
            await ExecuteOnMasterAsync(connectionString, name => $"CREATE DATABASE [{name}]");
        if (await TableExistsAsync(connectionString, "PanelUserMenu") && await db.Set<PanelUserEntity>().AnyAsync(u => u.UserName == "admin"))
        {
            await SeedMoreTestDataAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), connectionString, databaseFolder, companyIds, log);
            return;
        }

        var devFolder = Path.GetFullPath(Path.Combine(databaseFolder, "..", "tools", "PanelBuildCheck", "Database"));
        if (!await TableExistsAsync(connectionString, "PanelUser"))
            foreach (var file in new[] { "00_base_schema.dev.sql", "00b_existing_data.dev.sql" })
                await RunScriptAsync(connectionString, Path.Combine(devFolder, file), log);

        foreach (var file in new[] { "01b_drop_legacy_indexes.sql", "02_modifications.sql", "03_new_tables.sql", "04_seed_permissions.sql", "05_seed_facility_permissions.sql" })
            await RunScriptAsync(connectionString, Path.Combine(databaseFolder, file), log);

        await SeedUsersAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), companyIds);
        await SeedMoreTestDataAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), connectionString, databaseFolder, companyIds, log);
        log.LogInformation("کاربران نمونه ساخته شدند (رمز = نام کاربری)");
    }

    /// <summary>
    /// همان اسکریپت تحویلی 08b_more_test_data.sql با پیشوند خالی و شناسهٔ شرکت‌های Facility.
    /// اسکریپت هش رمز admin را کپی می‌کند؛ اینجا رمز هر کاربر تازه نام کاربری‌اش می‌شود.
    /// </summary>
    private static async Task SeedMoreTestDataAsync(ApplicationDBContext db, IPasswordHasher hasher, string connectionString, string databaseFolder,
        IReadOnlyDictionary<string, string> companyIds, ILogger log)
    {
        if (await db.Set<PanelUserEntity>().AnyAsync(u => u.UserName == "branch3")) return;

        var sql = await File.ReadAllTextAsync(Path.Combine(databaseFolder, "08b_more_test_data.sql"));
        string Set(string text, string variable, string value) =>
            System.Text.RegularExpressions.Regex.Replace(text, $@"(DECLARE @{variable}\s+N?VARCHAR\(\d+\)\s*=\s*N?')[^']*'", m => m.Groups[1].Value + value + "'");
        sql = Set(sql, "Prefix", "");
        sql = Set(sql, "TemplateUserName", "admin");
        foreach (var (key, id) in companyIds) sql = Set(sql, key + "CompanyId", id);
        var script = Path.Combine(Path.GetTempPath(), "08b_more_test_data.dev.sql");
        await File.WriteAllTextAsync(script, sql);
        await RunScriptAsync(connectionString, script, log);

        var adminHash = await db.Set<PanelUserEntity>().Where(u => u.UserName == "admin").Select(u => u.PasswordHash).SingleAsync();
        foreach (var user in await db.Set<PanelUserEntity>().Where(u => u.UserName != "admin" && u.PasswordHash == adminHash).ToListAsync())
            user.ChangePasswordHash(hasher.Hash(user.UserName));
        await db.SaveChangesAsync();
    }

    /// <summary>همان کاربران بک‌اند شبیه‌سازی‌شدهٔ فرانت (frontend/src/mock/state.ts).</summary>
    private static async Task SeedUsersAsync(ApplicationDBContext db, IPasswordHasher hasher, IReadOnlyDictionary<string, string> companyIds)
    {
        var now = DateTime.Now;
        var roles = await db.Set<RoleEntity>().Include(r => r.RolePanelMenus).ThenInclude(rm => rm.PanelMenu).ToDictionaryAsync(r => r.Title);
        (string User, string FullName, string Code, string Branch, string BranchName, string Role, string? Company)[] users =
        [
            ("admin", "مدیر سامانه", "001", "150000", "ستاد مرکزی", "admin", null),
            ("digital", "کارشناس شعبهٔ دیجیتال", "002", "150001", "شعبهٔ دیجیتال", "digital_branch", null),
            ("branch", "کارشناس شعبه بازار", "399", "150002", "شعبه بازار تهران", "branch_user", null),
            ("branch2", "کارشناس شعبه ونک", "402", "150003", "شعبه ونک", "branch_user", null),
            ("manager", "مدیر شرکت آلفا", "501", "150002", "شعبه بازار تهران", "company_manager", companyIds["Alfa"]),
            ("hr.alfa", "منابع انسانی آلفا", "502", "150002", "شعبه بازار تهران", "company_hr", companyIds["Alfa"]),
            ("manager3", "مدیر شرکت گاما", "503", "150003", "شعبه ونک", "company_manager", companyIds["Gamma"]),
        ];
        foreach (var u in users.Where(u => !db.Set<PanelUserEntity>().Any(x => x.UserName == u.User)))
        {
            var parts = u.FullName.Split(' ', 2);
            var person = new PersonEntity
            {
                FirstName = parts[0], LastName = parts.ElementAtOrDefault(1),
                MobileNumber = "0912000" + u.Code.PadLeft(4, '0'), NationalCardSeries = "", CreationTime = now,
            };
            db.Add(person);
            await db.SaveChangesAsync();

            var user = PanelUserEntity.Create(person.Id, u.User, hasher.Hash(u.User), u.FullName, u.Code, null, now);
            user.SetBranch(u.Branch, u.BranchName);
            user.ReplaceRoles([roles[u.Role]], u.Company);
            db.Add(user);
            await db.SaveChangesAsync();
        }
    }

    private static async Task RunScriptAsync(string connectionString, string path, ILogger log)
    {
        var sql = await File.ReadAllTextAsync(path);
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        foreach (var batch in System.Text.RegularExpressions.Regex.Split(sql, @"^\s*GO\b.*$", System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(batch)) continue;
            await using var command = new SqlCommand(batch, connection) { CommandTimeout = 120 };
            await command.ExecuteNonQueryAsync();
        }
        log.LogInformation("اسکریپت {File} اجرا شد", Path.GetFileName(path));
    }

    private static async Task<bool> DatabaseExistsAsync(string connectionString)
    {
        var name = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        await using var connection = new SqlConnection(Master(connectionString));
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT DB_ID(@name)", connection);
        command.Parameters.AddWithValue("@name", name);
        return await command.ExecuteScalarAsync() is not (null or DBNull);
    }

    private static async Task ExecuteOnMasterAsync(string connectionString, Func<string, string> sql)
    {
        var name = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        await using var connection = new SqlConnection(Master(connectionString));
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql(name.Replace("]", "]]")), connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<bool> TableExistsAsync(string connectionString, string table)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT OBJECT_ID(@t)", connection);
        command.Parameters.AddWithValue("@t", "dbo." + table);
        return await command.ExecuteScalarAsync() is not (null or DBNull);
    }

    private static string Master(string connectionString) =>
        new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" }.ConnectionString;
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

public sealed class DevUserRepository(ApplicationDBContext db) : IUserRepository
{
    public async Task<PanelUserLoginModel> CheckPanelUserByUserNameAsync(string userName, CancellationToken cancellationToken)
    {
        var name = userName?.Trim().ToLowerInvariant();
        // مثل نسخهٔ فعلی پروژه: فقط کاربر فعال
        var user = await db.Set<PanelUserEntity>().Include(u => u.Person).FirstOrDefaultAsync(u => u.UserName == name && u.IsActive, cancellationToken);
        return user == null ? null : new PanelUserLoginModel { Id = user.Id, UserName = user.UserName, Password = user.PasswordHash, MobileNumber = user.Person?.MobileNumber };
    }
}

public sealed class NoActiveTokenRepository : IActiveTokenRepository
{
    public Task InsertTokenAsync(ActiveTokenModel token, CancellationToken cancellationToken) => Task.CompletedTask;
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
