using OmidBank.Common;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Identity;

namespace OmidBank.IdentityAdmin.Endpoints.Host.IoC;

public static class IoCInitialization
{
    public const string CorsPolicy = "Panel";

    public static IServiceCollection Initialize(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMemoryCache();
        AddDistributedCache(services, configuration);
        DependencyInjection.Initialize(services, configuration);
        RemoveAppAuthorizationWithoutAuthenticator(services);

        services.InitializeBusinessDependency(configuration);
        services.InitializeApplicationDependency(configuration);
        return services;
    }

    /// <summary>
    /// The captcha answer must be readable by whichever instance gets the login, so stage/prod use Redis
    /// (ConnectionStrings:Redis). Without it the in-memory cache from Infrastructure.Services stays (one instance only).
    /// </summary>
    private static void AddDistributedCache(IServiceCollection services, IConfiguration configuration)
    {
        var redis = configuration.GetConnectionString("Redis");
        if (string.IsNullOrWhiteSpace(redis))
            return;

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redis;
            options.InstanceName = "identity-admin:";
        });
    }

    /// <summary>
    /// Common registers its app-user authorization filters, which need an <see cref="IUserAuthenticator"/> from the
    /// host. This service authorizes with its own panel filter, so they are removed; otherwise the container fails to
    /// build in Development, where every registration is validated.
    /// </summary>
    private static void RemoveAppAuthorizationWithoutAuthenticator(IServiceCollection services)
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(IUserAuthenticator)))
            return;

        Type[] needAuthenticator =
            [typeof(AppAuthorization), typeof(AppAuthorizationAttribute), typeof(AppUserWithNewMobileNumberAttribute)];
        foreach (var descriptor in services.Where(descriptor => needAuthenticator.Contains(descriptor.ServiceType)).ToList())
            services.Remove(descriptor);
    }
}
