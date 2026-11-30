using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Abstractions;

/// <summary>Makes the captcha shown before Login; its answer is checked once by <see cref="ICaptchaValidator"/>.</summary>
public interface ICaptchaIssuer
{
    Task<CaptchaResponse> IssueAsync(CancellationToken ct);
}
