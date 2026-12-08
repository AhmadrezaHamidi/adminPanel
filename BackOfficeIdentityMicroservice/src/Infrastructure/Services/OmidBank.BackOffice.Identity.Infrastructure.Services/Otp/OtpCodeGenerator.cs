using System.Security.Cryptography;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Otp;

/// <summary>A random 6-digit code (CSPRNG). Development replaces it with the fixed code (Development/DevelopmentMocks).</summary>
public sealed class OtpCodeGenerator : IOtpCodeGenerator
{
    public OtpCode Next() => OtpCode.Of(RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6"));
}
