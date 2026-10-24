using FacilityManagement.Common.Authorization;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Admin.Api.DevIdentity;

/// <summary>تنظیمات Identity جعلی: Identity:Mock = true (و محیط Production نباشد). Identity:MockJwtSecret اختیاری است.</summary>
public static class DevIdentityOptions
{
    private const string DefaultSecret = "facility-dev-identity-secret-do-not-use-in-production";

    public static bool Enabled(IConfiguration configuration, IHostEnvironment environment) =>
        configuration.GetValue<bool>("Identity:Mock") && !environment.IsProduction();

    public static string Secret(IConfiguration configuration) => configuration["Identity:MockJwtSecret"] is { Length: > 0 } s ? s : DefaultSecret;
}

public static class DevIdentityRegistration
{
    /// <summary>بعد از AddFacilityPanel صدا زده شود تا این ثبت، Identity واقعی را بپوشاند.</summary>
    public static IServiceCollection AddDevIdentity(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<DevUserCatalog>();
        services.AddScoped<IPanelAccessProvider, DevIdentityProvider>();
        return services;
    }

    private sealed record LoginRequest(string? Username, string? Password, string? CaptchaToken, string? CaptchaValue);

    private static object Body(bool ok, int status, string? message, object? data) => new { isSuccess = ok, statusCode = status, message, data };

    /// <summary>
    /// همان مسیرهایی که فرانت از Admin.Api ِ Identity می‌خواهد (با ADMIN_API_URL = آدرس همین سرویس):
    ///   GET Authentication/Generate · POST Authentication/Login (توکن JWT در بدنه، بدون کوکی) · GET Authentication/Logout · GET Panel/Me (و همان خروجی در GET Panel/Profile)
    ///   GET DevIdentity/Users  فهرست کاربران و دامنه‌شان (شمارهٔ شرکت و شعبه از دادهٔ پنل)
    /// </summary>
    public static IEndpointRouteBuilder MapDevIdentity(this IEndpointRouteBuilder app)
    {
        const string captchaValue = "1234";
        var svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"120\" height=\"40\"><rect width=\"120\" height=\"40\" fill=\"#eee\"/><text x=\"14\" y=\"28\" font-size=\"24\">" + captchaValue + "</text></svg>";

        app.MapGet("/Authentication/Generate", () => Results.Json(Body(true, 200, null,
            new { token = "dev-captcha", image = "data:image/svg+xml;utf8," + Uri.EscapeDataString(svg), devValue = captchaValue })));

        app.MapPost("/Authentication/Login", async (LoginRequest request, DevUserCatalog catalog, IConfiguration configuration, TimeProvider time, CancellationToken ct) =>
        {
            if (request.CaptchaValue != captchaValue)
                return Results.Json(Body(false, 400, "کد امنیتی اشتباه یا منقضی است.", null), statusCode: 400);
            var user = string.IsNullOrWhiteSpace(request.Username) ? null : await catalog.FindAsync(request.Username, ct);
            if (user == null || request.Password != user.UserName)
                return Results.Json(Body(false, 400, "InvalidPassword", null), statusCode: 400);
            var token = DevJwt.Create(DevIdentityOptions.Secret(configuration), user.UserName, time.GetUtcNow(), TimeSpan.FromHours(8));
            return Results.Json(Body(true, 200, null, new { token }));
        });

        app.MapGet("/Authentication/Logout", () => Results.Json(Body(true, 200, null, null)));

        var profile = async (HttpContext http) =>
        {
            var access = await PanelAccessHttpContext.LoadAsync(http);
            if (access == null) return Results.Json(Body(false, 401, "Unauthorized", null), statusCode: 401);
            return Results.Json(Body(true, 200, null, new
            {
                panelUserId = access.PanelUserId, userName = access.UserName, fullName = access.FullName, userCode = access.UserCode,
                branchCode = access.BranchCode, branchName = access.BranchName, scopeType = (int)access.ScopeType, scopeId = access.ScopeId,
                keys = access.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
            }));
        };

        app.MapGet("/Panel/Me", profile);                  // همان قرارداد Identity واقعی (فرانت از این می‌خواند)
        app.MapGet("/Panel/Profile", profile);              // همان خروجی با نام profile

        app.MapGet("/DevIdentity/Users", async (DevUserCatalog catalog, CancellationToken ct) =>
            Results.Json(Body(true, 200, "رمز هر کاربر = نام کاربری", (await catalog.GetAllAsync(ct)).Select(u => new
            {
                userName = u.UserName, password = u.UserName, fullName = u.FullName, role = u.Role, scopeType = u.Scope.ToString(), scopeId = u.ScopeId,
                branchCode = u.BranchCode, branchName = u.BranchName,
            }))));
        return app;
    }
}
