using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

/// <summary>
/// Panel login in two steps (pentest WSTG-AUTH-06):
/// Login (captcha + password) → [LoginChangePassword when the password is temporary] → LoginOtp (SMS code) → token.
/// </summary>
public interface IAuthenticationService
{
    Task<Result<LoginResponse>> Login(LoginRequest request, CancellationToken ct);

    Task<Result<LoginResponse>> ChangeTemporaryPassword(LoginChangePasswordRequest request, CancellationToken ct);

    Task<Result<LoginResponse>> VerifyOtp(LoginOtpRequest request, CancellationToken ct);

    Task<Result<LoginResponse>> ResendOtp(ResendLoginOtpRequest request, CancellationToken ct);

    Task<Result<bool>> Logout(CancellationToken ct);

    /// <summary>«تغییر رمز من» for a signed-in user; ends every session (also this one).</summary>
    Task<Result<bool>> ChangeMyPassword(ChangeMyPasswordRequest request, CancellationToken ct);

    /// <summary>Step-up: password re-entry that opens sensitive admin actions for <c>Login:StepUpMinutes</c>.</summary>
    Task<Result<int>> StepUp(StepUpRequest request, CancellationToken ct);
}
