using Admin.Api.Middlewares;
using Admin.Api.Swagger;
using FacilityManagement.Application;
using FacilityManagement.Application.Authorization;
using FacilityManagement.Infrastructure;
using FacilityManagement.IoC;
using FacilityManagement.Services.Services;
using Microsoft.AspNetCore.Mvc.Versioning;

// ─────────────────────────────────────────────────────────────────────────────
// میزبان پنل Facility (مثل Admin.Api ِ Identity): شرکت‌ها، پرسنل، وام، تأییدها، داشبورد، گزارش تغییرات.
// ورود و توکن از Identity است (Admin.Api ِ Identity)؛ این‌جا فقط [RequirePermission].
// ─────────────────────────────────────────────────────────────────────────────

var builder = WebApplication.CreateBuilder(args);
const string CORSPolicy = "_FACILITY_ADMIN_CORS_POLICY";

// لایه‌ها (همان ترتیب Identity): زیرساخت ← Application ← Repositoryها (Scrutor)
builder.Services.InfrastructureRegisterServices(builder.Configuration).AddApplicationService(builder.Configuration);
DependencyContainer.RegisterServices(builder.Services);

// مجوز پنل: توکن (کوکی یا Authorization: Bearer) ← Identity Internal/Authorization/Resolve ← PanelAccess
builder.Services.AddIdentityAuthorization(builder.Configuration);
var bypassPermissions = BypassPanelAccessProvider.Enabled(builder.Configuration, builder.Environment);
if (bypassPermissions)
    builder.Services.AddScoped<IPanelAccessProvider, BypassPanelAccessProvider>();   // فقط توسعه/تست: جای Identity
builder.Services.AddScoped<IFacilityCurrentUser, FacilityCurrentUserAccessor>();

builder.Services.AddCors(options =>
{
    options.AddPolicy(CORSPolicy, policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>();
        if (origins is { Length: > 0 }) policy.WithOrigins(origins).AllowCredentials();
        else policy.AllowAnyOrigin();
        policy.AllowAnyHeader().AllowAnyMethod();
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

if (!app.Environment.IsProduction())
    app.UseFacilitySwagger();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("FacilityPanel:ApplyMigrationsOnStartup"))
    await app.Services.InitialiseFacilityDatabaseAsync();                // Migrationها (SQL Server) / ساخت جداول (SQLite محلی)
if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("FacilityPanel:SeedSampleData"))
    await app.Services.SeedFacilitySampleDataAsync();                   // فقط توسعه: ۳ شرکت، ۱۴ پرسنل، ۸ درخواست در همهٔ وضعیت‌ها

app.UseRouting();
app.UseCors(CORSPolicy);
app.MapControllers();
app.Run();

/// <summary>برای WebApplicationFactory در تست‌ها.</summary>
public partial class Program
{
}
