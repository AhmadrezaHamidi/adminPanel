using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace OmidBank.BackOffice.Identity.Client;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// همه‌چیز در یک خط: <c>builder.Services.AddBackOfficeIdentityAuthentication(builder.Configuration);</c>
    /// Redis از ConnectionStrings:Redis خوانده می‌شود؛ خالی باشد فقط کش حافظه (L1) داریم (برای Development و تست).
    /// </summary>
    public static IServiceCollection AddBackOfficeIdentityAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BackOfficeIdentityAuthOptions>()
            .Bind(configuration.GetSection(BackOfficeIdentityAuthOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<PanelAccessCache>();

        var redis = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redis))
        {
            // یک اتصال مشترک برای Cache، Pub/Sub و Health Check. AbortOnConnectFail=false: اگر Redis موقتاً نباشد سرویس
            // بالا می‌آید و HybridCache با L1 کار می‌کند تا اتصال برگردد.
            var config = ConfigurationOptions.Parse(redis);
            config.AbortOnConnectFail = false;
            var connection = new Lazy<IConnectionMultiplexer>(() => ConnectionMultiplexer.Connect(config));
            services.TryAddSingleton(_ => connection.Value);
            services.AddStackExchangeRedisCache(o =>
            {
                o.InstanceName = "omidbank:";
                o.ConnectionMultiplexerFactory = () => Task.FromResult(connection.Value);
            });
            services.AddHostedService<SessionRevocationListener>();
        }
        else
        {
            services.AddHostedService<RedisRequiredGuard>();
        }

        services.AddHybridCache(o =>
        {
            o.MaximumPayloadBytes = 64 * 1024;
            o.DefaultEntryOptions = new() { Expiration = TimeSpan.FromMinutes(1), LocalCacheExpiration = TimeSpan.FromSeconds(30) };
        });

        services.AddHttpClient<BackOfficeIdentityAccessClient>((sp, http) =>
            {
                var o = sp.GetRequiredService<IOptions<BackOfficeIdentityAuthOptions>>().Value;
                http.BaseAddress = new Uri(o.BaseUrl.TrimEnd('/') + "/");
            })
            // کوکی هر درخواست دستی فرستاده می‌شود؛ ظرف کوکی مشترک باعث می‌شد نشست یک کاربر برای کاربر دیگر فرستاده شود.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { UseCookies = false })
            .AddStandardResilienceHandler(configuration.GetSection($"{BackOfficeIdentityAuthOptions.SectionName}:Resilience"));

        services.AddAuthentication(BackOfficeIdentityAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, BackOfficeIdentityAuthenticationHandler>(BackOfficeIdentityAuthenticationHandler.SchemeName, null);

        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, PermissionHandler>();
        services.AddAuthorizationBuilder()
            // امن به‌صورت پیش‌فرض: هر Endpoint بدون AllowAnonymous کاربر واردشده می‌خواهد.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder(BackOfficeIdentityAuthenticationHandler.SchemeName)
                .RequireAuthenticatedUser().Build());

        return services;
    }
}
