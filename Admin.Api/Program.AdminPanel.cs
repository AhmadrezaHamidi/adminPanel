// ─────────────────────────────────────────────────────────────────────────────
// نمونهٔ Program.cs — فقط خطوط علامت‌دار [AdminPanel] را به Program.cs فعلی اضافه کن.
// بقیه (Redis، JWT، MediatR، DbContext، Versioning) همان تنظیمات فعلی پروژه است.
// ─────────────────────────────────────────────────────────────────────────────
using Admin.Api.Swagger;
using IdentityService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// … تنظیمات فعلی پروژه: DbContext، Redis، JWT، MediatR(اسکن اسمبلی Application)، ApiVersioning …

builder.Services.AddAdminPanelUserManagement(builder.Configuration);   // [AdminPanel] سرویس‌ها، Repositoryها، فیلتر مجوز
builder.Services.AddAdminSwagger();                                    // [AdminPanel] Swagger + راهنمای Flowها

var app = builder.Build();

if (!app.Environment.IsProduction())   // ⚠ اگر Swagger در Production هم لازم است، این شرط را بردار
    app.UseAdminSwagger();                                             // [AdminPanel]

app.UseRouting();
// app.UseCors(...)   ← اگر فرانت روی دامنهٔ دیگر است: AllowCredentials() لازم است چون احراز هویت با کوکی است
app.MapControllers();
app.Run();

public partial class Program;
