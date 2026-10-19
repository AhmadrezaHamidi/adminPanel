#nullable enable
using IdentityService.Common.Authorization;
using IdentityService.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using OmidBank.Common.Cache;
using OmidBank.Common.Cookie;

namespace Admin.Api.Authorization;

/// <summary>
/// دسترسی کاربر پنل از جدول‌های موجود، بدون جدول جدید:
///   کلیدها = PanelMenu.ActionName ردیف‌های فعالِ نقش‌های فعال کاربر (PanelUserRole ← Role ← RolePanelMenu ← PanelMenu)
///   دامنه  = Role.AllowedScopeType نقش‌ها، با PanelUser.BranchCode (شعبه) یا PanelUser.CompanyId (شرکت)
/// نشست همان نشست ورود فعلی است: کلید Redis «TosanUserSessionId» و JWT (مثل AuthenticationUserAdminByCookie).
/// </summary>
public sealed class PanelAccessProvider(
    ApplicationDBContext db,
    OmidBank.Common.JwtHelper.IJwtService jwtService,
    IRedisCacheManager cache) : IPanelAccessProvider
{
    /// <summary>فقط ردیف‌هایی از PanelMenu که ActionName آن‌ها با این پیشوندها شروع شود کلید مجوز حساب می‌شوند.</summary>
    private static readonly string[] KeyPrefixes = ["facility.", "admin."];

    public string? ReadToken(HttpContext httpContext)
    {
        if (httpContext.Request.Cookies.TryGetValue(CookieKey.Token, out var token) && !string.IsNullOrWhiteSpace(token))
            return token;
        var header = httpContext.Request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header["Bearer ".Length..].Trim() : null;
    }

    public async Task<PanelAccess?> GetByTokenAsync(string token, CancellationToken cancellationToken)
    {
        // خروج یا خروج اجباری کلید Redis را پاک می‌کند ← نشست باطل
        if (cache.Read(string.Format(CacheKey.TosanUserSessionId, token)) == null)
            return null;

        var valid = jwtService.ValidateToken(token);
        if (!valid.Item1)
            return null;

        return await GetByUserIdAsync((int)valid.Item3.UserId, cancellationToken);
    }

    public async Task<PanelAccess?> GetByUserIdAsync(int panelUserId, CancellationToken cancellationToken)
    {
        var user = await db.PanelUser.AsNoTracking().Include(u => u.Person)
            .FirstOrDefaultAsync(u => u.Id == panelUserId && u.IsActive, cancellationToken);
        if (user is null)
            return null;

        var roles = await db.PanelUserRole.AsNoTracking()
            .Where(ur => ur.PanelUserId == panelUserId && ur.Role.IsActive)
            .Select(ur => new { ur.RoleId, ur.Role.AllowedScopeType })
            .ToListAsync(cancellationToken);
        if (roles.Count == 0)
            return null;

        var roleIds = roles.Select(r => r.RoleId).ToList();
        var keys = (await db.RolePanelMenu.AsNoTracking()
                .Where(rm => roleIds.Contains(rm.RoleId) && rm.PanelMenu.IsActive && rm.PanelMenu.ActionName != null)
                .Select(rm => rm.PanelMenu.ActionName!)
                .ToListAsync(cancellationToken))
            .Where(k => KeyPrefixes.Any(p => k.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // یک دامنه برای کاربر: اگر یکی از نقش‌ها سراسری است سراسری، وگرنه همهٔ نقش‌ها باید یک نوع باشند
        var types = roles.Select(r => (PanelScopeType)r.AllowedScopeType).Distinct().ToList();
        PanelScopeType scopeType;
        string? scopeId;
        if (types.Contains(PanelScopeType.Global)) { scopeType = PanelScopeType.Global; scopeId = null; }
        else if (types.Count != 1) return null;                                            // داده ناسازگار ← بسته
        else if (types[0] == PanelScopeType.Branch) { scopeType = PanelScopeType.Branch; scopeId = user.BranchCode; }
        else { scopeType = PanelScopeType.Company; scopeId = user.CompanyId; }
        if (scopeType != PanelScopeType.Global && string.IsNullOrWhiteSpace(scopeId))
            return null;                                                                   // نقش شعبه/شرکت بدون شعبه/شرکت ← بسته

        var fullName = user.Person is null ? null : $"{user.Person.FirstName} {user.Person.LastName}".Trim();
        return new PanelAccess(user.Id, user.UserName, fullName, user.UserCode, user.BranchCode, user.BranchName,
            scopeType, scopeId?.Trim(), keys);
    }
}
