using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

namespace OmidBank.Common.Helper.Http;

public static class HttpHelperServiceCollectionExtensions
{
    /// <summary>
    /// Config key shared with OmidBank.Observability (Observability:OmidHttpClientName).
    /// HttpHelper must use the same named client so ExternalHttpLoggingHandler applies.
    /// </summary>
    public const string OmidHttpClientNameKey = "Observability:OmidHttpClientName";

    public const string DefaultOmidHttpClientName = "OmidClient";

    public static IServiceCollection AddHttpHelper(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<HttpResilienceOptions>(configuration.GetSection(HttpResilienceOptions.SectionName));

        var resilience = configuration.GetSection(HttpResilienceOptions.SectionName).Get<HttpResilienceOptions>()
            ?? new HttpResilienceOptions();

        // App-wide primary handler pool. Named clients that replace the primary handler must call
        // ApplyConnectionPool themselves (see CoreBanking Tosan).
        services.ConfigureHttpClientDefaults(builder =>
        {
            builder.ConfigurePrimaryHttpMessageHandler(() => CreateSocketsHttpHandler(resilience));
            builder.SetHandlerLifetime(Timeout.InfiniteTimeSpan);
        });

        var clientName = configuration[OmidHttpClientNameKey];
        if (string.IsNullOrWhiteSpace(clientName))
            clientName = DefaultOmidHttpClientName;
        else
            clientName = clientName.Trim();

        services.AddHttpClient<IHttpHelper, HttpHelper>(clientName).AddOmidResilience(configuration);

        return services;
    }

    /// <summary>
    /// Builds a pooled <see cref="SocketsHttpHandler"/> from <see cref="HttpResilienceOptions"/>.
    /// </summary>
    public static SocketsHttpHandler CreateSocketsHttpHandler(HttpResilienceOptions? options = null)
    {
        var handler = new SocketsHttpHandler { UseCookies = false };
        ApplyConnectionPool(handler, options ?? new HttpResilienceOptions());
        return handler;
    }

    /// <summary>
    /// Applies MaxConnectionsPerServer / PooledConnectionLifetime to an existing primary handler
    /// (for clients that must customize SSL, certs, connect timeout, etc.).
    /// </summary>
    public static void ApplyConnectionPool(SocketsHttpHandler handler, HttpResilienceOptions options)
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(options);

        handler.MaxConnectionsPerServer = Math.Max(1, options.MaxConnectionsPerServer);
        handler.PooledConnectionLifetime = TimeSpan.FromMinutes(Math.Max(1, options.PooledConnectionLifetimeMinutes));
    }

    /// <summary>
    /// Same timeout, retry, and circuit breaker as <see cref="AddHttpHelper"/>, for a named client that cannot
    /// share the default handler (for example a client certificate).
    /// </summary>
    public static IHttpClientBuilder AddOmidResilience(this IHttpClientBuilder builder, IConfiguration configuration)
    {
        var resilience = configuration.GetSection(HttpResilienceOptions.SectionName).Get<HttpResilienceOptions>()
            ?? new HttpResilienceOptions();

        builder.AddStandardResilienceHandler(options => Apply(options, resilience));
        return builder;
    }

    private static void Apply(HttpStandardResilienceOptions options, HttpResilienceOptions resilience)
    {
        var attemptTimeout = TimeSpan.FromSeconds(resilience.TimeoutSeconds);
        var totalTimeout = TimeSpan.FromSeconds(
            resilience.TimeoutSeconds * (resilience.RetryCount + 1) + resilience.RetryBackoffSeconds * resilience.RetryCount);

        options.AttemptTimeout.Timeout = attemptTimeout;
        options.TotalRequestTimeout.Timeout = totalTimeout;

        options.Retry.MaxRetryAttempts = resilience.RetryCount;
        options.Retry.Delay = TimeSpan.FromSeconds(resilience.RetryBackoffSeconds);

        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(resilience.CircuitBreaker.SamplingDurationSeconds);
        options.CircuitBreaker.FailureRatio = resilience.CircuitBreaker.FailureRatio;
        options.CircuitBreaker.MinimumThroughput = resilience.CircuitBreaker.MinimumThroughput;
        options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(resilience.CircuitBreaker.BreakDurationSeconds);
    }
}
