using Admin.Api.DevIdentity;
using Admin.Api.Extensions;
using Admin.Api.Middlewares;
using Admin.Api.Swagger;
using FacilityManagement.Application.Authorization;
using FacilityManagement.Infrastructure;
using FacilityManagement.IoC;
using Microsoft.AspNetCore.Mvc.Versioning;

// ─────────────────────────────────────────────────────────────────────────────
// میزبان پنل Facility (مثل Admin.Api ِ Identity): شرکت‌ها، پرسنل، وام، تأییدها، داشبورد، گزارش تغییرات.
// ورود و توکن از Identity است (Admin.Api ِ Identity)؛ این‌جا فقط [RequirePermission].
// ─────────────────────────────────────────────────────────────────────────────

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false); // پنتست: نسخهٔ سرور (Server: Kestrel) لو نرود
const string CORSPolicy = "_FACILITY_ADMIN_CORS_POLICY";

// همهٔ لایه‌ها + مجوز پنل (FacilityManagement.IoC.ServiceCollectionExtensions)
builder.Services.AddFacilityPanel(builder.Configuration, builder.Environment);
var bypassPermissions = BypassPanelAccessProvider.Enabled(builder.Configuration, builder.Environment);
var devIdentity = DevIdentityOptions.Enabled(builder.Configuration, builder.Environment);
if (devIdentity) builder.Services.AddDevIdentity();                       // Identity جعلی (فقط توسعه/تست)، جای Identity واقعی می‌نشیند

builder.Services.AddCors(options =>
{
    options.AddPolicy(CORSPolicy, policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>();
        if (origins is { Length: > 0 }) policy.WithOrigins(origins).AllowCredentials();
        else policy.AllowAnyOrigin();
        // دانلودها (نمونهٔ اکسل پرسنل، فایل‌ها): فرانت روی origin دیگر باید نام فایل را بخواند
        policy.AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("Content-Disposition");
    });
});

builder.Services.AddControllers();
builder.Services.AddFacilityErrorHandling();

// نسخهٔ API مثل Identity؛ پیش‌فرض ۲ تا فرانت بدون هدر x-api-version هم کار کند.
builder.Services.AddApiVersioning(opt =>
{
    opt.DefaultApiVersion = new ApiVersion(2, 0);
    opt.AssumeDefaultVersionWhenUnspecified = true;
    opt.ReportApiVersions = true;
    opt.ApiVersionReader = ApiVersionReader.Combine(new UrlSegmentApiVersionReader(),
        new HeaderApiVersionReader("x-api-version"),
        new MediaTypeApiVersionReader("x-api-version"));
});
builder.Services.AddVersionedApiExplorer(setup =>
{
    setup.GroupNameFormat = "'v'VVV";
    setup.SubstituteApiVersionInUrl = true;
});
builder.Services.AddFacilitySwagger();

var app = builder.Build();

if (bypassPermissions)
    app.Logger.LogWarning("FacilityPanel:BypassPermissions is ON: every request runs as a global user with all Facility keys. Never enable this outside development/test.");

app.UseFacilityErrorHandling();                                           // باید اولین middleware باشد
app.UseSecurityHeaders();                                                 // پنتست WSTG-CONF-01 و FILE-11 (Extensions/SecurityHeadersExtensions.cs)

if (!app.Environment.IsProduction())
    app.UseFacilitySwagger();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("FacilityPanel:ApplyMigrationsOnStartup"))
    await app.Services.InitialiseFacilityDatabaseAsync();                // Migrationها (SQL Server)
if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("FacilityPanel:SeedSampleData"))
    await app.Services.SeedFacilitySampleDataAsync();                   // فقط توسعه: ۳ شرکت، ۱۴ پرسنل، ۸ درخواست در همهٔ وضعیت‌ها

app.UseRouting();
app.UseCors(CORSPolicy);
if (devIdentity)
{
    app.Logger.LogWarning("Identity:Mock is ON: login, JWT and Panel/Profile are served by this service; users and company numbers come from the panel data (GET /DevIdentity/Users). Never enable this outside development/test.");
    app.MapDevIdentity();
}
app.MapControllers();
app.Run();

/// <summary>برای WebApplicationFactory در تست‌ها.</summary>
public partial class Program
{
}
