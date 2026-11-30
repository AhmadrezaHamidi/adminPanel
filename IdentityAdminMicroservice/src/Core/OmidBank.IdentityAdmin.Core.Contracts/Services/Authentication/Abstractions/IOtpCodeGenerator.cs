using OmidBank.IdentityAdmin.Core.Domain.LoginChallenges;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Abstractions;

public interface IOtpCodeGenerator
{
    /// <summary>A random 6-digit code; the fixed test code only in Development with Sms:TestMode.</summary>
    OtpCode Next();
}
