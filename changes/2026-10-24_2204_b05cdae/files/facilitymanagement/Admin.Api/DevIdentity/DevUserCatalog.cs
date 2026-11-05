using FacilityManagement.Common.Authorization;
using FacilityManagement.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Admin.Api.DevIdentity;

/// <summary>کاربر Identity جعلی؛ رمز = نام کاربری.</summary>
public sealed record DevUser(
    int PanelUserId,
    string UserName,
    string FullName,
    string Role,
    PanelScopeType Scope,
    string? ScopeId,
    string BranchCode,
    string BranchName);

/// <summary>
/// فهرست کاربران Identity جعلی؛ از دادهٔ خود پنل Facility ساخته می‌شود (نه از Identity):
///   admin، digital                    سراسری
///   branch.{کد شعبه}                  برای هر شعبه‌ای که شرکتی دارد (دامنهٔ شعبه)
///   manager.{شناسهٔ شرکت}، hr.{شناسهٔ شرکت}   برای هر شرکت (دامنهٔ شرکت: شماره و شعبهٔ شرکت از panel.Companies)
/// و نام‌های کوتاه صفحهٔ ورود فرانت (branch، branch2، manager، manager3، hr.alfa) که با نام شرکت پیدا می‌شوند.
/// با شرکت یا شعبهٔ تازه، کاربرهایش بعد از چند ثانیه (کش) خودکار پیدا می‌شوند.
/// </summary>
public sealed class DevUserCatalog
{
    private const string CacheKey = "facility:dev-identity:users";
    private static readonly TimeSpan CacheTime = TimeSpan.FromSeconds(5);

    private readonly FacilityDBContext _db;
    private readonly IMemoryCache _cache;

    public DevUserCatalog(FacilityDBContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<IReadOnlyList<DevUser>> GetAllAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(CacheKey, out IReadOnlyList<DevUser>? cached) && cached != null)
            return cached;
        var users = Build(await _db.Companies.AsNoTracking().Where(c => c.DeletedAt == null)
            .OrderBy(c => c.Id).Select(c => new CompanyRow(c.Id, c.Name, c.BranchCode)).ToListAsync(ct));
        _cache.Set(CacheKey, users, CacheTime);
        return users;
    }

    public async Task<DevUser?> FindAsync(string userName, CancellationToken ct) =>
        (await GetAllAsync(ct)).FirstOrDefault(u => string.Equals(u.UserName, userName, StringComparison.OrdinalIgnoreCase));

    public sealed record CompanyRow(long Id, string Name, string BranchCode);

    public static IReadOnlyList<DevUser> Build(IReadOnlyList<CompanyRow> companies)
    {
        var users = new List<DevUser>
        {
            new DevUser(1, "admin", "ادمین (مدیر سامانه)", DevRoles.Admin, PanelScopeType.Global, null, "150000", "ستاد مرکزی"),
            new DevUser(2, "digital", "شعبهٔ دیجیتال", DevRoles.Digital, PanelScopeType.Global, null, "150001", "شعبهٔ دیجیتال"),
        };

        var branches = companies.Select(c => c.BranchCode).Distinct().OrderBy(b => b, StringComparer.Ordinal).ToList();
        for (var i = 0; i < branches.Count; i++)
            users.Add(new DevUser(1000 + i, "branch." + branches[i], "کاربر شعبهٔ " + branches[i], DevRoles.Branch,
                PanelScopeType.Branch, branches[i], branches[i], "شعبهٔ " + branches[i]));

        foreach (var c in companies)
        {
            users.Add(new DevUser((int)(10000 + c.Id * 2), "manager." + c.Id, "مدیر " + c.Name, DevRoles.Manager,
                PanelScopeType.Company, c.Id.ToString(), c.BranchCode, "شعبهٔ " + c.BranchCode));
            users.Add(new DevUser((int)(10001 + c.Id * 2), "hr." + c.Id, "منابع انسانی " + c.Name, DevRoles.Hr,
                PanelScopeType.Company, c.Id.ToString(), c.BranchCode, "شعبهٔ " + c.BranchCode));
        }

        // نام‌های کوتاه صفحهٔ ورود فرانت (DEV_USERS در LoginPage.tsx)
        void Alias(string alias, string target)
        {
            var t = users.FirstOrDefault(u => u.UserName == target);
            if (t != null && users.All(u => u.UserName != alias)) users.Add(t with { UserName = alias });
        }
        Alias("branch", "branch.150002");
        Alias("branch2", "branch.150003");
        var alfa = companies.FirstOrDefault(c => c.Name.Contains("آلفا"));
        var gamma = companies.FirstOrDefault(c => c.Name.Contains("گاما"));
        if (alfa != null) { Alias("manager", "manager." + alfa.Id); Alias("hr.alfa", "hr." + alfa.Id); }
        if (gamma != null) Alias("manager3", "manager." + gamma.Id);
        return users;
    }
}
