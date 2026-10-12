// ─────────────────────────────────────────────────────────────────────────────
// نمونهٔ Program.cs پنل Facility — فقط خطوط [Facility] را به Program.cs فعلی اضافه کن.
// ─────────────────────────────────────────────────────────────────────────────
using FacilityPanel.Api;
using FacilityPanel.Api.Swagger;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// … تنظیمات فعلی پروژه: DbContext، MediatR، Minio، ApiVersioning …

builder.Services.AddFacilityPanelAuthorization(builder.Configuration);   // [Facility] مجوز از Identity
builder.Services.AddFacilitySwagger();                                    // [Facility] Swagger + راهنمای Flowها

var app = builder.Build();

if (!app.Environment.IsProduction())
    app.UseFacilitySwagger();                                             // [Facility]

app.UseRouting();
app.MapControllers();
app.Run();

public partial class Program;
