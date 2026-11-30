using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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
        var resilience = configuration.GetSection(HttpResilienceOptions.SectionName).Get<HttpResilienceOptions>() ?? new HttpResilienceOptions();
        services.Configure<HttpResilienceOptions>(configuration.GetSection(HttpResilienceOptions.SectionName));

        var clientName = configuration[OmidHttpClientNameKey];
        if (string.IsNullOrWhiteSpace(clientName))
            clientName = DefaultOmidHttpClientName;
        else
            clientName = clientName.Trim();

        services.AddHttpClient<IHttpHelper, HttpHelper>(clientName).AddStandardResilienceHandler(options =>
        {
            var attemptTimeout = TimeSpan.FromSeconds(resilience.TimeoutSeconds);
            var totalTimeout = TimeSpan.FromSeconds(resilience.TimeoutSeconds * (resilience.RetryCount + 1) + resilience.RetryBackoffSeconds * resilience.RetryCount);

            options.AttemptTimeout.Timeout = attemptTimeout;
            options.TotalRequestTimeout.Timeout = totalTimeout;

            options.Retry.MaxRetryAttempts = resilience.RetryCount;
            options.Retry.Delay = TimeSpan.FromSeconds(resilience.RetryBackoffSeconds);

            options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(resilience.CircuitBreaker.SamplingDurationSeconds);
            options.CircuitBreaker.FailureRatio = resilience.CircuitBreaker.FailureRatio;
            options.CircuitBreaker.MinimumThroughput = resilience.CircuitBreaker.MinimumThroughput;
            options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(resilience.CircuitBreaker.BreakDurationSeconds);
        });

        return services;
    }
}
