using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Otp.Options;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Otp;

public sealed class OtpCodeGenerator(IOptions<OtpOptions> options) : IOtpCodeGenerator
{
    public OtpCode Next() => options.Value.TestMode
        ? OtpCode.Of(options.Value.TestCode)
        : OtpCode.Of(RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6"));
}
