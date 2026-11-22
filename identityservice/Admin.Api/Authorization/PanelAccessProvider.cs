#nullable enable
using OmidBank.Common.Authorization;
using IdentityService.Domain.Services.UserManagementPanel;
using OmidBank.Common.Cache;
using OmidBank.Common.Cookie;

namespace Admin.Api.Authorization;

/// <summary>
/// دسترسی کاربر پنل از جدول‌های موجود، بدون جدول جدید:
///   کلیدها = PanelMenu.ActionName ردیف‌های فعالِ نقش‌های فعال کاربر (PanelUserRole ← Role ← RolePanelMenu ← PanelMenu)
///   دامنه  = Role.AllowedScopeType نقش‌ها، با PanelUser.BranchCode (شعبه) یا PanelUser.CompanyId (شرکت)
/// نشست همان نشست ورود فعلی است: کلید Redis «TosanUserSessionId» و JWT.
/// کوئری‌ها در IPanelAccessQueryRepository (Infrastructure)؛ اینجا فقط قاعدهٔ دامنه.
/// </summary>
public sealed class PanelAccessProvider(
    IPanelAccessQueryRepository repository,
    OmidBank.Common.JwtHelper.IJwtService jwtService,
    IRedisCacheManager cache,
    IHttpContextAccessor httpContextAccessor,
    ILogger<PanelAccessProvider> logger) : IPanelAccessProvider
{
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

        // پنتست WSTG-SESS-07: توکن فقط از همان دستگاهی که با آن وارد شده (هش User-Agent)؛ نشست قدیمی بدون کلید ← مثل قبل
        var device = cache.Read(IdentityService.Application.Handler.Admin.PanelSessionDevice.Key(token));
        if (!string.IsNullOrEmpty(device))
        {
            var httpContext = httpContextAccessor.HttpContext;
            if (httpContext is null || device != IdentityService.Application.Handler.Admin.PanelSessionDevice.Fingerprint(httpContext))
            {
                logger.LogWarning("Panel session rejected: token used from a different device (User-Agent changed)");
                return null;
            }
        }

        var valid = jwtService.ValidateToken(token);
        if (!valid.Item1)
            return null;

        var access = await GetByUserIdAsync((int)valid.Item3.UserId, cancellationToken);

        // پنتست WSTG-AUTH-06: بعد از Login و قبل از Authentication/LoginTotp هیچ کلیدی ندارد (مثل MustChangePassword)
        if (access != null && IdentityService.Application.Handler.Admin.TotpLoginHandler.IsPending(cache, token))
            access = access with { Keys = new HashSet<string>() };
        return access;
    }

    public async Task<PanelAccess?> GetByUserIdAsync(int panelUserId, CancellationToken cancellationToken)
    {
        var user = await repository.GetActivePanelUserAsync(panelUserId, cancellationToken);
        if (user is null)
            return null;

        var roles = await repository.GetActiveRoleScopesAsync(panelUserId, cancellationToken);
        if (roles.Count == 0)
            return null;

        var roleIds = roles.Select(r => r.RoleId).ToList();
        var roleKeys = await repository.GetActiveRoleKeysAsync(roleIds, cancellationToken);
        var keys = roleKeys.Select(k => k.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // دامنه فقط از نقش‌هایی که کلید پنل می‌دهند. نقش‌های قدیمی بی‌کلید (مثل SuperAdmin یا Operator) به‌خاطر
        // پیش‌فرض ستون AllowedScopeType = 0 «سراسری» هستند؛ اگر حساب شوند، کاربر شعبه/شرکت که چنین نقشی هم دارد
        // ناخواسته همهٔ شعبه‌ها و شرکت‌ها را می‌بیند. اگر هیچ نقشی کلید ندارد، همهٔ نقش‌ها (کاربر به‌هرحال تبی نمی‌بیند).
        var keyedRoleIds = roleKeys.Select(k => k.RoleId).ToHashSet();
        var scopeRoles = roles.Where(r => keyedRoleIds.Contains(r.RoleId)).ToList();
        if (scopeRoles.Count == 0)
            scopeRoles = roles;

        // یک دامنه برای کاربر: اگر یکی از نقش‌ها سراسری است سراسری (scopeId = null یعنی «همه»)، وگرنه همهٔ نقش‌ها باید یک نوع باشند
        var types = scopeRoles.Select(r => (PanelScopeType)r.AllowedScopeType).Distinct().ToList();
        PanelScopeType scopeType;
        string? scopeId;
        if (types.Contains(PanelScopeType.Global)) { scopeType = PanelScopeType.Global; scopeId = null; }
        else if (types.Count != 1)
        {
            // داده ناسازگار ← بسته؛ لاگ برای پشتیبانی (کاربر فقط 401 می‌بیند)
            logger.LogWarning("Panel access closed: user {PanelUserId} has roles with different scope types {ScopeTypes}",
                panelUserId, string.Join(",", types));
            return null;
        }
        else if (types[0] == PanelScopeType.Branch) { scopeType = PanelScopeType.Branch; scopeId = user.BranchCode; }
        else { scopeType = PanelScopeType.Company; scopeId = user.CompanyId; }
        if (scopeType != PanelScopeType.Global && string.IsNullOrWhiteSpace(scopeId))
        {
            // نقش شعبه/شرکت بدون شعبه/شرکت ← بسته
            logger.LogWarning("Panel access closed: user {PanelUserId} has a {ScopeType} role but no {Field}",
                panelUserId, scopeType, scopeType == PanelScopeType.Branch ? "BranchCode" : "CompanyId");
            return null;
        }

        // پنتست WSTG-AUTH-03: تا رمز را عوض نکند هیچ کلیدی ندارد؛ فقط endpointهای بی‌کلید (MyPassword، Logout، Panel/Profile) کار می‌کنند
        if (user.MustChangePassword) keys.Clear();

        var fullName = user.Person is null ? null : $"{user.Person.FirstName} {user.Person.LastName}".Trim();
        return new PanelAccess(user.Id, user.UserName, fullName, user.UserCode, user.BranchCode, user.BranchName,
            scopeType, scopeId?.Trim(), keys);
    }
}
