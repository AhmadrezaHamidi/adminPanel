using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using OmidBank.BackOffice.Identity.Client;
using OmidBank.ResourceSample.Api.Reports;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddBackOfficeIdentityAuthentication(builder.Configuration);
builder.Services.AddSingleton<IBranchReportSource, SampleBranchReportSource>();
builder.Services.AddSingleton<BranchReportService>();

var health = builder.Services.AddHealthChecks();
if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Redis")))
    health.AddRedis(sp => sp.GetRequiredService<IConnectionMultiplexer>(), name: "redis", tags: ["ready"]);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();
app.MapReportEndpoints();

app.Run();

/// <summary>برای WebApplicationFactory در تست‌ها.</summary>
public partial class Program;
