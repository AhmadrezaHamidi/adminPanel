using Microsoft.AspNetCore.Http;

namespace OmidBank.Common.Authorization;

/// <summary>
/// دسترسی کاربر پنل از روی توکن. پیاده‌سازی: FacilityManagement.Services.Services.IdentityAuthorizationService (Identity Resolve) در Facility، و PanelAccessProvider در Admin.Api ِ Identity.
/// null یعنی توکن نامعتبر، نشست باطل یا کاربر غیرفعال.
/// </summary>
public interface IPanelAccessProvider
{
    Task<PanelAccess?> GetByTokenAsync(string token, CancellationToken cancellationToken);

    /// <summary>توکن درخواست جاری: کوکی پنل یا هدر Authorization: Bearer.</summary>
    string? ReadToken(HttpContext httpContext);
}
