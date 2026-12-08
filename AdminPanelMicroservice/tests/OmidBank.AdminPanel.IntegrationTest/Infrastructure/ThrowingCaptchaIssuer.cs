using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.AdminPanel.IntegrationTest.Infrastructure;

/// <summary>A captcha issuer that fails with an unexpected exception, to see what a 500 shows the client.</summary>
public sealed class ThrowingCaptchaIssuer : ICaptchaIssuer
{
    public const string SecretDetail = "secret-detail-from-the-database-driver";

    public Task<CaptchaResponse> IssueAsync(CancellationToken ct) => throw new InvalidOperationException(SecretDetail);
}
