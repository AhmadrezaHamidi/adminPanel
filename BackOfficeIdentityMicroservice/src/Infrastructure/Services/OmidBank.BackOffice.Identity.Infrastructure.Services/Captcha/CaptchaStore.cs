namespace OmidBank.AdminPanel.Infrastructure.Services.Captcha;

internal static class CaptchaStore
{
    public static string Key(Guid token) => $"admin-panel:captcha:{token:N}";
}
