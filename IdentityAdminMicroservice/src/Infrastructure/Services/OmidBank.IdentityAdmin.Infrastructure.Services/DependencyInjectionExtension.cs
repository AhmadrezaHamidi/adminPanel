using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;
using OmidBank.IdentityAdmin.Infrastructure.Services.Captcha;
using OmidBank.IdentityAdmin.Infrastructure.Services.Captcha.Options;
using OmidBank.IdentityAdmin.Infrastructure.Services.Otp;
using OmidBank.IdentityAdmin.Infrastructure.Services.Otp.Options;
using OmidBank.IdentityAdmin.Infrastructure.Services.Passwords;
using OmidBank.IdentityAdmin.Infrastructure.Services.Shahkar;
using OmidBank.IdentityAdmin.Infrastructure.Services.Shahkar.Options;
using OmidBank.IdentityAdmin.Infrastructure.Services.Sms;
using OmidBank.IdentityAdmin.Infrastructure.Services.Sms.Options;
using OmidBank.IdentityAdmin.Infrastructure.Services.Tokens;
using OmidBank.IdentityAdmin.Infrastructure.Services.Tokens.Options;

namespace OmidBank.IdentityAdmin.Infrastructure.Services;

public static class DependencyInjectionExtension
{
    /// <summary>
    /// The captcha needs an <c>IDistributedCache</c> shared by every instance (Redis on stage/prod); the Host adds it.
    /// Without one, the in-memory cache only works with a single instance.
    /// </summary>
    public static IServiceCollection AddThirdPartyServices(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));
        services.Configure<OtpOptions>(config.GetSection(OtpOptions.SectionName));
        services.Configure<SmsOptions>(config.GetSection(SmsOptions.SectionName));
        services.Configure<ShahkarOptions>(config.GetSection(ShahkarOptions.SectionName));
        services.Configure<CaptchaOptions>(config.GetSection(CaptchaOptions.SectionName));
        services.AddDistributedMemoryCache();

        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        services.AddSingleton<IOtpCodeGenerator, OtpCodeGenerator>();
        services.AddScoped<ISmsSender, SmsSender>();
        services.AddScoped<IIdentityVerifier, ShahkarIdentityVerifier>();
        services.AddScoped<ICaptchaValidator, CaptchaValidator>();
        services.AddScoped<ICaptchaIssuer, CaptchaIssuer>();

        services.AddProviderClient(SmsOptions.HttpClientName,
            config[$"{SmsOptions.SectionName}:BaseUrl"], config.GetValue($"{SmsOptions.SectionName}:TimeoutSeconds", 10));
        services.AddProviderClient(ShahkarOptions.HttpClientName,
            config[$"{ShahkarOptions.SectionName}:BaseUrl"], config.GetValue($"{ShahkarOptions.SectionName}:TimeoutSeconds", 10));

        return services;
    }

    /// <summary>No retries on POST: a retried SMS is a second code on the user's phone.</summary>
    private static void AddProviderClient(this IServiceCollection services, string name, string? baseUrl, int timeoutSeconds)
    {
        var url = string.IsNullOrWhiteSpace(baseUrl) ? "http://localhost/" : baseUrl.TrimEnd('/') + "/";
        services.AddHttpClient(name, client => client.BaseAddress = new Uri(url))
            .AddStandardResilienceHandler(resilience =>
            {
                resilience.Retry.DisableForUnsafeHttpMethods();
                resilience.AttemptTimeout.Timeout = TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds));
                resilience.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds) * 2);
            });
    }
}
