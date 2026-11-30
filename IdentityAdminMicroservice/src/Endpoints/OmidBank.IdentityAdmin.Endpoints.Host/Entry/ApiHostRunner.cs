using Microsoft.AspNetCore.HttpOverrides;
using OmidBank.Common.Observability.Middlewares;
using OmidBank.IdentityAdmin.Endpoints.Host.Development;
using OmidBank.IdentityAdmin.Endpoints.Host.HealthCheck;
using OmidBank.IdentityAdmin.Endpoints.Host.IoC;
using OmidBank.IdentityAdmin.Endpoints.WebApi.Security;
using Scalar.AspNetCore;

namespace OmidBank.IdentityAdmin.Endpoints.Host.Entry;

/// <summary>
/// API pipeline helpers. <see cref="WebApplication.CreateBuilder"/> must stay in Program entry for WebApplicationFactory.
/// </summary>
public static class ApiHostRunner
{
    public static void ConfigureServices(WebApplicationBuilder builder)
    {
        if (builder.Environment.IsDevelopment())
            builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

        DevelopmentDatabase.EnsureTestModeNotInProduction(builder.Configuration, builder.Environment);
        builder.Services.Initialize(builder.Configuration);
        if (builder.Environment.IsDevelopment())
            builder.Services.AddDevelopmentTools(builder.Configuration);
    }

    /// <summary>Development only: migrations and the first admin, as configured in the "Development" section.</summary>
    public static Task PrepareAsync(WebApplication app) =>
        app.Environment.IsDevelopment() ? DevelopmentDatabase.PrepareAsync(app) : Task.CompletedTask;

    public static void ConfigurePipeline(WebApplication app)
    {
        // Behind the gateway: the client's IP for the throttle and the security events (KnownProxies in config).
        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
        });

        app.UseHttpsRedirection();
        app.UseCors(IoCInitialization.CorsPolicy);

        // Request logging and exception → status mapping from OmidBank.Common.
        app.UseMiddleware<RequestSummaryMiddleware>();
        app.UseMiddleware<SecurityEventMiddleware>();

        app.MapControllers();
        app.AddHealthCheckFeature();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }
    }
}
