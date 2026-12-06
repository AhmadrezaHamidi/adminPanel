using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Abstractions;

namespace OmidBank.AdminPanel.Infrastructure.Services.Sms;

/// <summary>
/// Adapter for Otp:TestMode (Development and Staging): sends nothing, the code is always Otp:TestCode.
/// Chosen at startup instead of an <c>if</c> inside the real sender.
/// </summary>
public sealed class TestModeSmsSender : ISmsSender
{
    public Task<bool> SendLoginCodeAsync(string mobile, string code, CancellationToken ct) => Task.FromResult(true);
}
