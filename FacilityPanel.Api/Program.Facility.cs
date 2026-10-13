// ─────────────────────────────────────────────────────────────────────────────
// نمونهٔ Program.cs پنل Facility — فقط خطوط [Facility] را به Program.cs فعلی اضافه کن.
// ─────────────────────────────────────────────────────────────────────────────
using FacilityPanel.Api;
using FacilityPanel.Api.Swagger;
using FacilityService.Application.AdminPanel;
using FacilityService.Infrastructure.AdminPanel;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// … تنظیمات فعلی پروژه: DbContext، MediatR، Minio، ApiVersioning …

builder.Services.AddFacilityPanelAuthorization(builder.Configuration);   // [Facility] مجوز از Identity
builder.Services.AddFacilityPanelApplication();                           // [Facility] Handlerها + تبدیل خطای قاعده به پاسخ
builder.Services.AddFacilityPanelData(builder.Configuration);             // [Facility] DbContext پنل و فایل‌ها (اسکریپت: Database/Facility)
builder.Services.AddFacilitySwagger();                                    // [Facility] Swagger + راهنمای Flowها

var app = builder.Build();

if (!app.Environment.IsProduction())
    app.UseFacilitySwagger();                                             // [Facility]
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("FacilityPanel:ApplyMigrationsOnStartup"))
    await app.Services.MigrateFacilityPanelDatabaseAsync();               // [Facility] Migrationها (SQL Server) / ساخت جداول (SQLite محلی)
if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("FacilityPanel:SeedSampleData"))
    await app.Services.SeedFacilityPanelSampleDataAsync();                // فقط توسعه: دادهٔ نمونهٔ فرانت (۳ شرکت، ۸ پرسنل، ۳ درخواست)

app.UseRouting();
app.MapControllers();
app.Run();

public partial class Program;
