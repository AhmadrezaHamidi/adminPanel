using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>A captcha issuer that fails with an unexpected exception, to see what a 500 shows the client.</summary>
public sealed class ThrowingCaptchaIssuer : ICaptchaIssuer
{
    public const string SecretDetail = "secret-detail-from-the-database-driver";

    public Task<CaptchaResponse> IssueAsync(CancellationToken ct) => throw new InvalidOperationException(SecretDetail);
}
