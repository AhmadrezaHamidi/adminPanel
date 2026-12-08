using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.AdminPanel.Core.Domain.LoginChallenges;
using OmidBank.AdminPanel.Infrastructure.Services.Otp.Options;

namespace OmidBank.AdminPanel.Infrastructure.Services.Otp;

public sealed class OtpCodeGenerator(IOptions<OtpOptions> options) : IOtpCodeGenerator
{
    public OtpCode Next() => options.Value.TestMode
        ? OtpCode.Of(options.Value.TestCode)
        : OtpCode.Of(RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6"));
}
