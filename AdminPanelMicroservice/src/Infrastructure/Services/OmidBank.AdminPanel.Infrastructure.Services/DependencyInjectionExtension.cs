using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;
using OmidBank.AdminPanel.Infrastructure.Services.Captcha;
using OmidBank.AdminPanel.Infrastructure.Services.Captcha.Options;
using OmidBank.AdminPanel.Infrastructure.Services.Otp;
using OmidBank.AdminPanel.Infrastructure.Services.Otp.Options;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelSessions.Abstractions;
using OmidBank.AdminPanel.Infrastructure.Services.Passwords;
using OmidBank.AdminPanel.Infrastructure.Services.SecurityEvents;
using OmidBank.AdminPanel.Infrastructure.Services.Sessions;
using OmidBank.AdminPanel.Infrastructure.Services.Sessions.Options;
using OmidBank.AdminPanel.Infrastructure.Services.Shahkar;
using OmidBank.AdminPanel.Infrastructure.Services.Shahkar.Options;
using OmidBank.AdminPanel.Infrastructure.Services.Shahkar.Provider;
using OmidBank.AdminPanel.Infrastructure.Services.Sms;
using OmidBank.AdminPanel.Infrastructure.Services.Sms.OmidTech;
using OmidBank.AdminPanel.Infrastructure.Services.Sms.Options;
using OmidBank.AdminPanel.Infrastructure.Services.Tokens;
using OmidBank.AdminPanel.Infrastructure.Services.Tokens.Options;

namespace OmidBank.AdminPanel.Infrastructure.Services;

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
        services.Configure<SessionRevocationOptions>(config.GetSection(SessionRevocationOptions.SectionName));
        services.AddDistributedMemoryCache();

        // Adapter: رمز جدید bcrypt؛ هش قدیمی Identity با ILegacyPasswordVerifier چک و بعد از ورود bcrypt می‌شود.
        services.AddSingleton<BcryptPasswordHasher>();
        services.AddSingleton<ILegacyPasswordVerifier, Pbkdf2LegacyPasswordVerifier>();
        services.AddSingleton<IPasswordHasher, UpgradingPasswordHasher>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        services.AddSingleton<IOtpCodeGenerator, OtpCodeGenerator>();
        // Adapter: پورت‌های ISmsSender و IIdentityVerifier روی کلاینت OmidTech و شاهکار.
        services.AddScoped<OmidTechSmsClient>();
        if (config.GetValue<bool>($"{OtpOptions.SectionName}:TestMode"))
            services.AddScoped<ISmsSender, TestModeSmsSender>();
        else
            services.AddScoped<ISmsSender, OmidTechSmsSender>();
        services.AddScoped<ShahkarClient>();
        services.AddScoped<IIdentityVerifier, ShahkarIdentityVerifier>();
        // ترتیب مهم است: اول لاگ (هیچ‌وقت خطا نمی‌دهد)، بعد جدول append-only.
        services.AddScoped<ISecurityEventSink, LogSecurityEventSink>();
        services.AddScoped<ISecurityEventSink, DatabaseSecurityEventSink>();
        services.AddScoped<ICaptchaValidator, CaptchaValidator>();
        services.AddScoped<ICaptchaIssuer, CaptchaIssuer>();
        // TryAdd: اگر Host با ConnectionStrings:Redis نسخهٔ Redis را قبلاً ثبت کرده باشد، همان می‌ماند.
        services.TryAddSingleton<ISessionRevocationPublisher, NoSessionRevocationPublisher>();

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
