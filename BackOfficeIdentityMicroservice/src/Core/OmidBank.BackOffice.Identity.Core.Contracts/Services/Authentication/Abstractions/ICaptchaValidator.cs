namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

/// <summary>Pentest WSTG-AUTH-02. One use: the captcha is removed even when the answer is wrong.</summary>
public interface ICaptchaValidator
{
    Task<bool> ValidateAsync(Guid captchaToken, string? captchaValue, CancellationToken ct);
}
