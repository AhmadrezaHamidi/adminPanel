using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

public interface IOtpCodeGenerator
{
    /// <summary>A random 6-digit code; the fixed code 123456 only in Development (DevelopmentMocks).</summary>
    OtpCode Next();
}
