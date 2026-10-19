// ─────────────────────────────────────────────────────────────────────────────
// نمونهٔ Program.cs — فقط خطوط علامت‌دار [AdminPanel] را به Program.cs فعلی اضافه کن.
// بقیه (Redis، JWT، MediatR، DbContext، Versioning) همان تنظیمات فعلی پروژه است.
// ─────────────────────────────────────────────────────────────────────────────
using Admin.Api.Swagger;
using IdentityService.Infrastructure;
using Admin.Api.Development;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// … تنظیمات فعلی پروژه: DbContext، Redis، JWT، MediatR(اسکن اسمبلی Application)، ApiVersioning …

builder.Services.AddAdminPanelUserManagement(builder.Configuration);   // [AdminPanel] سرویس‌ها، Repositoryها، فیلتر مجوز
builder.Services.AddAdminSwagger();                                    // [AdminPanel] Swagger + راهنمای Flowها
if (builder.Environment.IsDevelopment())
    builder.Services.AddAdminDevelopmentHost(builder.Configuration);    // فقط این ریپو: Redis/JWT/DbContext توسعه (_stubs)

var app = builder.Build();

if (!app.Environment.IsProduction())   // ⚠ اگر Swagger در Production هم لازم است، این شرط را بردار
    app.UseAdminSwagger();                                             // [AdminPanel]

if (app.Environment.IsDevelopment())                                   // فقط این ریپو: دیتابیس Base + اسکریپت‌های 01b..05 + کاربران نمونه
    await app.Services.InitializeAdminDevelopmentDatabaseAsync(
        app.Configuration["DevSeed:DatabaseFolder"] ?? Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "..", "Database")),   // identityservice\Database
        new Dictionary<string, string>
        {
            ["Alfa"] = app.Configuration["DevSeed:AlfaCompanyId"] ?? "1", ["Gamma"] = app.Configuration["DevSeed:GammaCompanyId"] ?? "3",
            ["Delta"] = app.Configuration["DevSeed:DeltaCompanyId"] ?? "4", ["Zeta"] = app.Configuration["DevSeed:ZetaCompanyId"] ?? "6",
        });

app.UseRouting();
// app.UseCors(...)   ← اگر فرانت روی دامنهٔ دیگر است: AllowCredentials() لازم است چون احراز هویت با کوکی است
app.MapControllers();
app.Run();

public partial class Program;
