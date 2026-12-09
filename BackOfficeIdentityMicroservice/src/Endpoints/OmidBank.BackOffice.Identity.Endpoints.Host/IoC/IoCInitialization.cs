using OmidBank.Common;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Identity;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelSessions.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Login;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Sessions;
using StackExchange.Redis;

namespace OmidBank.BackOffice.Identity.Endpoints.Host.IoC;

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
    /// (ConnectionStrings:Redis). Without it the in-memory cache from Infrastructure.Services stays (one instance only),
    /// which only Development allows: elsewhere ExternalServicesGuard refuses to start without ConnectionStrings:Redis.
    /// </summary>
    private static void AddDistributedCache(IServiceCollection services, IConfiguration configuration)
    {
        var redis = configuration.GetConnectionString("Redis");
        if (string.IsNullOrWhiteSpace(redis))
            return;

        // یک اتصال مشترک برای کپچا و انتشار بسته شدن نشست‌ها. AbortOnConnectFail=false: بدون Redis هم بالا می‌آید.
        var redisOptions = ConfigurationOptions.Parse(redis);
        redisOptions.AbortOnConnectFail = false;
        var connection = new Lazy<IConnectionMultiplexer>(() => ConnectionMultiplexer.Connect(redisOptions));
        services.AddSingleton(_ => connection.Value);
        services.AddStackExchangeRedisCache(options =>
        {
            // Redis prefix kept from before the rename to BackOffice.Identity (captcha keys, scripts read it).
            options.InstanceName = "admin-panel:"; // keep equal to CaptchaStore.RedisInstanceName
            options.ConnectionMultiplexerFactory = () => Task.FromResult(connection.Value);
        });
        services.AddSingleton<ISessionRevocationPublisher, RedisSessionRevocationPublisher>();
        services.AddSingleton<ILoginSprayGuard, RedisLoginSprayGuard>();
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
