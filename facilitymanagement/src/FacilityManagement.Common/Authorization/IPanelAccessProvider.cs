using Microsoft.AspNetCore.Http;

namespace FacilityManagement.Common.Authorization;

/// <summary>
/// دسترسی کاربر پنل از روی توکن. پیاده‌سازی در Facility: FacilityManagement.Services.Services.IdentityAuthorizationService (Identity Resolve).
/// null یعنی توکن نامعتبر، نشست باطل یا کاربر غیرفعال.
/// </summary>
public interface IPanelAccessProvider
{
    Task<PanelAccess?> GetByTokenAsync(string token, CancellationToken cancellationToken);

    /// <summary>توکن درخواست جاری: کوکی پنل یا هدر Authorization: Bearer.</summary>
    string? ReadToken(HttpContext httpContext);
}
