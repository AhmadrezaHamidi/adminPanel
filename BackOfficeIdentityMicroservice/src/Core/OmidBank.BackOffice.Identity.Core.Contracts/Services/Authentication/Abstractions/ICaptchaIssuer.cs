using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

/// <summary>Makes the captcha shown before Login; its answer is checked once by <see cref="ICaptchaValidator"/>.</summary>
public interface ICaptchaIssuer
{
    Task<CaptchaResponse> IssueAsync(CancellationToken ct);
}
