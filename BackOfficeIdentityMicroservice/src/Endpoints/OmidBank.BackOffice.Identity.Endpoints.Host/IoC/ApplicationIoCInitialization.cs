using OmidBank.BackOffice.Identity.Endpoints.Host.ErrorHandling;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Endpoints.Host.HealthCheck;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Controllers.Common;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Endpoints.Host.IoC;

public static class ApplicationIoCInitialization
{
    public static IServiceCollection InitializeApplicationDependency(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IRequestContext, HttpRequestContext>();
        services.AddApiAndDocumentation();
        services.AddHealthCheckExtension(configuration);
        services.AddPanelCors(configuration);
        return services;
    }

    /// <summary>
    /// Only the panel's origins (Cors:Origins), with credentials for the token cookie. Behind Kong it is left empty
    /// (an empty entry counts as none), because the gateway answers CORS and the header must not be sent twice.
    /// </summary>
    private static IServiceCollection AddPanelCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = (configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
            .Where(origin => !string.IsNullOrWhiteSpace(origin)).ToArray();
        services.AddCors(options => options.AddPolicy(IoCInitialization.CorsPolicy, policy =>
        {
            if (origins.Length == 0)
                return;

            policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
        }));
        return services;
    }

    private static IServiceCollection AddApiAndDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi();
        services.AddControllers(options =>
            {
                options.ModelMetadataDetailsProviders.Add(new BaseRequestValidationSuppressor());
                // هر کار ادمین (غیر GET) لاگ امنیتی AdminAction می‌خورد.
                options.Filters.Add<AdminActionAuditFilter>();
            })
            .AddApplicationPart(typeof(BackOfficeIdentityServiceController).Assembly)
            .AddNewtonsoftJson()
            .AddBadInputEnvelope();
        return services;
    }
}
