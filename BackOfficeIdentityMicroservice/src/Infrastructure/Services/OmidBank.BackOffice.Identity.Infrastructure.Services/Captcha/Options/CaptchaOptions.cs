namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Captcha.Options;

/// <summary>The "Captcha" section.</summary>
public class CaptchaOptions
{
    public const string SectionName = "Captcha";

    public int Length { get; set; } = 6;
    public int ExpireSeconds { get; set; } = 120;
}
