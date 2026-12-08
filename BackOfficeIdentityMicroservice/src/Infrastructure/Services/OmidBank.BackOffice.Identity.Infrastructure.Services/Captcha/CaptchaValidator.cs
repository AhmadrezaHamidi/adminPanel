using Microsoft.Extensions.Caching.Distributed;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Captcha;

/// <summary>One use: the stored answer is removed before it is compared (pentest WSTG-AUTH-02).</summary>
public sealed class CaptchaValidator(IDistributedCache cache) : ICaptchaValidator
{
    public async Task<bool> ValidateAsync(Guid captchaToken, string? captchaValue, CancellationToken ct)
    {
        if (captchaToken == Guid.Empty || string.IsNullOrWhiteSpace(captchaValue))
            return false;

        var key = CaptchaStore.Key(captchaToken);
        var stored = await cache.GetStringAsync(key, ct);
        await cache.RemoveAsync(key, ct);

        return !string.IsNullOrEmpty(stored)
               && string.Equals(stored, captchaValue.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
