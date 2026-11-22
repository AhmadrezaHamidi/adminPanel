using FacilityManagement.Api.Extensions;
using FacilityManagement.IoC;
using Microsoft.AspNetCore.Mvc.Versioning;
using Microsoft.OpenApi.Models;

// ─────────────────────────────────────────────────────────────────────────────
// میزبان داخلی Facility (مثل IdentityService.Api): endpointهای سرویس‌به‌سرویس با [FacilityInternalApiKey].
// پنل مدیریت (شرکت‌ها، پرسنل، وام، …) در Admin.Api است.
// ─────────────────────────────────────────────────────────────────────────────

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false); // پنتست: نسخهٔ سرور (Server: Kestrel) لو نرود

builder.Services.AddFacilityCore(builder.Configuration);   // FacilityManagement.IoC

builder.Services.AddControllers();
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
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v2", new OpenApiInfo { Title = "Facility Internal API", Version = "v2" });
    c.EnableAnnotations();
    c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = "X-Api-Key",
        Description = "کلید سرویس‌به‌سرویس (InternalApi:Key).",
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "ApiKey" } }] = new List<string>(),
    });
});

var app = builder.Build();
app.UseSecurityHeaders(); // پنتست WSTG-CONF-01 و FILE-11 (Extensions/SecurityHeadersExtensions.cs)

if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/swagger/v2/swagger.json", "Facility Internal v2"));
}

app.UseRouting();
app.MapControllers();
app.Run();

/// <summary>برای WebApplicationFactory در تست‌ها.</summary>
public partial class Program
{
}
