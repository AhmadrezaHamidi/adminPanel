namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Captcha;

internal static class CaptchaStore
{
    /// <summary>Must equal the InstanceName the Host gives AddStackExchangeRedisCache (IoCInitialization).</summary>
    public const string RedisInstanceName = "admin-panel:";

    public static string Key(Guid token) => $"admin-panel:captcha:{token:N}";
}
