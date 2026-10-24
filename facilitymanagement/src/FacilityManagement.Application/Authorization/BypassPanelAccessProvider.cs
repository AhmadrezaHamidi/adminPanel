using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace FacilityManagement.Application.Authorization;

/// <summary>
/// FacilityPanel:BypassPermissions = true ← بدون Identity، هر درخواست کاربر سراسری با همهٔ کلیدهای Facility است.
/// فقط توسعه/تست؛ در Production ثبت نمی‌شود (FacilityManagement.IoC.AddFacilityPanel). جای IdentityAuthorizationService به‌عنوان IPanelAccessProvider می‌نشیند،
/// پس [RequirePermission] و بقیهٔ کد بدون تغییر کار می‌کنند.
/// </summary>
public sealed class BypassPanelAccessProvider : IPanelAccessProvider
{
    public static readonly PanelAccess Access = new PanelAccess(
        0, "bypass", "کاربر آزمایشی (بدون Identity)", "000", null, null, PanelScopeType.Global, null,
        new HashSet<string>(typeof(FacilityPermissionKeys).GetFields()
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!), StringComparer.OrdinalIgnoreCase));

    public string? ReadToken(HttpContext httpContext) => "bypass";

    public Task<PanelAccess?> GetByTokenAsync(string token, CancellationToken cancellationToken) => Task.FromResult<PanelAccess?>(Access);

    /// <summary>دور زدن Identity فقط وقتی تنظیم روشن است و محیط Production نیست.</summary>
    public static bool Enabled(IConfiguration configuration, IHostEnvironment environment) =>
        configuration.GetValue<bool>("FacilityPanel:BypassPermissions") && !environment.IsProduction();
}
