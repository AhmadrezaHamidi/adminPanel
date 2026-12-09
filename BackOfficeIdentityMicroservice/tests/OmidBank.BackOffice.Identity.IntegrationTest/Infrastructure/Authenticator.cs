using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>
/// The panel login, step by step: captcha (its answer read from the real Redis) → password → SMS code (Development
/// mock) → [temporary password change, only after the right code] → session cookies.
/// </summary>
public sealed class Authenticator(BackOfficeIdentityApiFactory factory)
{
    /// <summary>DevelopmentMocks.OtpCode: in Development every code is this one and no SMS goes out.</summary>
    public const string OtpCode = "123456";

    public async Task<(Guid Token, string Answer)> CaptchaAsync(ApiClient client)
    {
        var captcha = (await client.GetAsync<CaptchaResponse>(Routes.Auth.Captcha)).ShouldSucceed();
        // Same key as the host's CaptchaStore; the cache adds its "admin-panel:" instance name.
        var answer = await factory.Services.GetRequiredService<IDistributedCache>()
            .GetStringAsync($"admin-panel:captcha:{captcha.Token:N}");
        return (captcha.Token, answer!);
    }

    public async Task<ApiResponse<LoginResponse>> LoginAsync(ApiClient client, string userName, string password)
    {
        var (token, answer) = await CaptchaAsync(client);
        return await client.PostAsync<LoginResponse>(Routes.Auth.Login, new LoginRequest
        {
            UserName = userName,
            Password = password,
            CaptchaToken = token,
            CaptchaValue = answer
        });
    }

    public Task<ApiResponse<LoginResponse>> ChangeTemporaryPasswordAsync(ApiClient client, Guid tracker, string newPassword) =>
        client.PostAsync<LoginResponse>(Routes.Auth.LoginChangePassword,
            new LoginChangePasswordRequest { OtpTracker = tracker, NewPassword = newPassword });

    public Task<ApiResponse<LoginResponse>> VerifyOtpAsync(ApiClient client, Guid tracker, string code = OtpCode) =>
        client.PostAsync<LoginResponse>(Routes.Auth.LoginOtp, new LoginOtpRequest { OtpTracker = tracker, Code = code });

    /// <summary>A user whose password is already permanent.</summary>
    public async Task<ApiClient> SignInAsync(string userName, string password, ApiClient? client = null)
    {
        client ??= factory.NewClient();
        var step = (await LoginAsync(client, userName, password)).ShouldSucceed();
        step.MustChangePassword.Should().BeFalse();
        return await FinishAsync(client, step.OtpTracker!.Value);
    }

    /// <summary>A new or reset user: the temporary password is replaced with <paramref name="newPassword"/> on the way.</summary>
    public async Task<ApiClient> SignInFirstTimeAsync(string userName, string temporaryPassword,
        string newPassword = TestData.Password, ApiClient? client = null)
    {
        client ??= factory.NewClient();
        var step = (await LoginAsync(client, userName, temporaryPassword)).ShouldSucceed();
        step.MustChangePassword.Should().BeTrue();
        var code = (await VerifyOtpAsync(client, step.OtpTracker!.Value)).ShouldSucceed();
        code.MustChangePassword.Should().BeTrue("the right code of a temporary password only unlocks the password change");
        var answer = await ChangeTemporaryPasswordAsync(client, step.OtpTracker.Value, newPassword);
        answer.ShouldSucceed();
        return client.Remember(answer.Headers);
    }

    private async Task<ApiClient> FinishAsync(ApiClient client, Guid tracker)
    {
        var answer = await VerifyOtpAsync(client, tracker);
        answer.ShouldSucceed();
        return client.Remember(answer.Headers);
    }
}
