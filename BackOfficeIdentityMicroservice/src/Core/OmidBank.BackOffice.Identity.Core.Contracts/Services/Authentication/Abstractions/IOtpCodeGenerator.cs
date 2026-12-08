using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

public interface IOtpCodeGenerator
{
    /// <summary>A random 6-digit code; the fixed test code only in Development with Sms:TestMode.</summary>
    OtpCode Next();
}
