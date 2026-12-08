using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Development;

/// <summary>Development: every login code is <see cref="DevelopmentMocks.OtpCode"/>.</summary>
public sealed class FixedOtpCodeGenerator : IOtpCodeGenerator
{
    public OtpCode Next() => OtpCode.Of(DevelopmentMocks.OtpCode);
}
