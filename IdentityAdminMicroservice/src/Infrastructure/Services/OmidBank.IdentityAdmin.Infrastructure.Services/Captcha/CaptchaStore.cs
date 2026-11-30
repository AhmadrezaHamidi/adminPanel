namespace OmidBank.IdentityAdmin.Infrastructure.Services.Captcha;

internal static class CaptchaStore
{
    public static string Key(Guid token) => $"identity-admin:captcha:{token:N}";
}
