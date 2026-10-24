using FacilityManagement.Common.Authorization;

namespace Admin.Api.DevIdentity;

/// <summary>
/// جای IdentityAuthorizationService وقتی Identity:Mock روشن است: بدون صدا زدن Identity، JWT توسعه را (امضا و انقضا) خودش چک می‌کند
/// و کاربر، نقش و دامنه (شرکت/شعبه) را از دادهٔ خود پنل (DevUserCatalog) می‌گیرد. [RequirePermission] بدون تغییر کار می‌کند.
/// توکن فقط از هدر Authorization: Bearer خوانده می‌شود.
/// </summary>
public sealed class DevIdentityProvider : IPanelAccessProvider
{
    private readonly DevUserCatalog _catalog;
    private readonly IConfiguration _configuration;
    private readonly TimeProvider _time;

    public DevIdentityProvider(DevUserCatalog catalog, IConfiguration configuration, TimeProvider time)
    {
        _catalog = catalog;
        _configuration = configuration;
        _time = time;
    }

    public string? ReadToken(HttpContext httpContext)
    {
        var header = httpContext.Request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header.Substring(7).Trim() : null;
    }

    public async Task<PanelAccess?> GetByTokenAsync(string token, CancellationToken cancellationToken)
    {
        var userName = DevJwt.ReadUserName(DevIdentityOptions.Secret(_configuration), token, _time.GetUtcNow());
        if (userName == null) return null;
        var user = await _catalog.FindAsync(userName, cancellationToken);
        return user == null ? null : ToAccess(user);
    }

    public static PanelAccess ToAccess(DevUser u) =>
        new PanelAccess(u.PanelUserId, u.UserName, u.FullName, "T" + u.PanelUserId, u.BranchCode, u.BranchName, u.Scope, u.ScopeId, DevRoles.Keys(u.Role));
}
