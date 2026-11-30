using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.ApplicationService.Services.Common;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.LoginChallenges;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.LoginThrottles;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.PanelSessions;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.PanelUsers;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Options;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Response;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.IdentityAdmin.Core.Domain.Common;
using OmidBank.IdentityAdmin.Core.Domain.Common.Exceptions;
using OmidBank.IdentityAdmin.Core.Domain.LoginChallenges;
using OmidBank.IdentityAdmin.Core.Domain.LoginChallenges.Exceptions;
using OmidBank.IdentityAdmin.Core.Domain.LoginThrottles;
using OmidBank.IdentityAdmin.Core.Domain.LoginThrottles.Exceptions;
using OmidBank.IdentityAdmin.Core.Domain.PanelSessions;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;
using OmidBank.IdentityAdmin.Core.Domain.SecurityEvents;
using OmidBank.IdentityAdmin.Core.DomainService.PanelSessions;
using OmidBank.IdentityAdmin.Resource.Globals.Errors;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Services.Authentication;

/// <summary>
/// Panel login. Step 1 <see cref="Login"/>: throttle (AUTH-01), captcha (AUTH-02), password (bcrypt, CRYP-03) →
/// a <see cref="LoginChallenge"/>. A temporary password (AUTH-03) is changed on the challenge with
/// <see cref="ChangeTemporaryPassword"/>. Step 2 <see cref="VerifyOtp"/>: the SMS code (AUTH-06) → a session
/// (SESS-07 device, SESS-09 concurrent limit) and its token. Every step writes a security event (LOG-02).
/// </summary>
public class AuthenticationService(
    IPanelUsersCommandRepository users,
    ILoginThrottlesCommandRepository throttles,
    ILoginChallengesCommandRepository challenges,
    IPanelSessionsCommandRepository sessions,
    IPanelSessionPolicy sessionPolicy,
    ICaptchaValidator captcha,
    ISmsSender sms,
    IOtpCodeGenerator otpCodes,
    IAccessTokenIssuer tokenIssuer,
    IPasswordHasher hasher,
    ISecurityEventLog securityLog,
    IRequestContext requestContext,
    IOptions<LoginOptions> options,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IAuthenticationService
{
    public async Task<Result<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var now = Now();
        var throttleKey = LoginThrottle.Normalize(request.UserName);
        var throttle = await throttles.RetrieveAsync(throttleKey, ct);
        try
        {
            throttle?.EnsureAllowed(now);
        }
        catch (LoginThrottledException exception)
        {
            return ServiceResults.Failure<LoginResponse>(EErrorCategory.Business, IdentityAdminErrorCodes.LoginThrottled, exception.Message);
        }

        if (!await captcha.ValidateAsync(request.CaptchaToken, request.CaptchaValue, ct))
            return ServiceResults.Failure<LoginResponse>(EErrorCategory.Validation, IdentityAdminErrorCodes.CaptchaInvalid,
                IdentityAdminErrorMessages.CaptchaInvalid);

        var user = await users.RetrieveByUserNameAsync(UserName.Normalize(request.UserName), ct);

        // The hash check runs for an unknown name too, so the answer time does not tell which names exist.
        var passwordRight = hasher.Verify(request.Password, user?.PasswordHash);
        if (user is null || !passwordRight || !user.IsActive)
        {
            var isNew = throttle is null;
            throttle ??= LoginThrottle.Start(throttleKey, now);
            var locked = throttle.RecordFailure(now);
            if (isNew)
                await throttles.InsertAsync(throttle, ct);
            else
                await throttles.UpdateAsync(throttle, ct);

            var reason = user is null ? "unknown user name" : !passwordRight ? "wrong password" : "inactive user";
            await securityLog.AddAsync(ESecurityEventType.LoginFailed, false, user?.BusinessId, request.UserName, reason, ct);
            if (locked)
                await securityLog.AddAsync(ESecurityEventType.UserLocked, false, user?.BusinessId, request.UserName,
                    $"{LoginThrottle.LockThreshold} wrong passwords", ct);

            await unitOfWork.SaveChangesAsync(ct);
            return LoginFailed();
        }

        if (throttle is not null)
        {
            throttle.Reset(now);
            await throttles.UpdateAsync(throttle, ct);
        }

        user.UpgradePasswordHash(request.Password, hasher, now);
        await users.UpdateAsync(user, ct);

        var device = Device();
        var challenge = LoginChallenge.Open(user, device, now);
        if (challenge.CanSendCode && !await SendCodeAsync(challenge, device, now, ct))
            return OtpSendFailed();

        await challenges.InsertAsync(challenge, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceResults.Success(StepResponse(challenge));
    }

    public async Task<Result<LoginResponse>> ChangeTemporaryPassword(LoginChangePasswordRequest request, CancellationToken ct)
    {
        var now = Now();
        var challenge = await challenges.RetrieveAsync(request.OtpTracker, ct);
        var user = challenge is null ? null : await users.RetrieveAsync(challenge.PanelUserId, ct);
        if (challenge is null || user is null)
            return ChallengeExpired();

        var device = Device();
        try
        {
            challenge.EnsureOpenFrom(device, now);
            user.ReplaceTemporaryPassword(PlainPassword.Of(request.NewPassword), hasher, now);
            challenge.MarkPasswordChanged(device, now);
        }
        catch (BusinessException exception)
        {
            await securityLog.WriteNowAsync(ESecurityEventType.PasswordChangeFailed, false, user.BusinessId,
                user.UserName.Value, exception.Message, ct);
            return ServiceResults.Failed<LoginResponse>(exception, IdentityAdminErrorCodes.LoginRejected);
        }

        if (!await SendCodeAsync(challenge, device, now, ct))
            return OtpSendFailed();

        await users.UpdateAsync(user, ct);
        await challenges.UpdateAsync(challenge, ct);
        await EndSessionsAsync(user, ESessionEndReason.PasswordChanged, now, ct);
        await securityLog.AddAsync(ESecurityEventType.PasswordChanged, true, user.BusinessId, user.UserName.Value,
            "temporary password replaced at login", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceResults.Success(StepResponse(challenge));
    }

    public async Task<Result<LoginResponse>> VerifyOtp(LoginOtpRequest request, CancellationToken ct)
    {
        var now = Now();
        var challenge = await challenges.RetrieveAsync(request.OtpTracker, ct);
        if (challenge is null)
            return ChallengeExpired();

        var device = Device();
        ELoginChallengeVerification verification;
        try
        {
            verification = challenge.Verify(request.Code, device, now);
        }
        catch (BusinessException exception)
        {
            return ServiceResults.Failed<LoginResponse>(exception, IdentityAdminErrorCodes.LoginRejected);
        }

        await challenges.UpdateAsync(challenge, ct);
        if (verification != ELoginChallengeVerification.Verified)
        {
            var locked = verification == ELoginChallengeVerification.Locked;
            await securityLog.AddAsync(ESecurityEventType.OtpFailed, false, challenge.PanelUserId, null,
                locked ? $"{LoginChallenge.MaxFails} wrong codes, challenge locked" : $"wrong code {challenge.Fails}", ct);
            await unitOfWork.SaveChangesAsync(ct);
            return locked
                ? ServiceResults.Failure<LoginResponse>(EErrorCategory.Business, IdentityAdminErrorCodes.OtpLocked, IdentityAdminErrorMessages.OtpLocked)
                : ServiceResults.Failure<LoginResponse>(EErrorCategory.Validation, IdentityAdminErrorCodes.OtpWrong, IdentityAdminErrorMessages.OtpWrong);
        }

        // Read again: the user may have been deactivated, or got a new password, since the password step.
        var user = await users.RetrieveAsync(challenge.PanelUserId, ct);
        if (user is null || !user.IsActive || user.MustChangePassword)
        {
            await securityLog.AddAsync(ESecurityEventType.LoginFailed, false, challenge.PanelUserId, user?.UserName.Value,
                "user changed during login", ct);
            await unitOfWork.SaveChangesAsync(ct);
            return LoginFailed();
        }

        var lifetime = options.Value.SessionLifetime;
        var token = tokenIssuer.Issue(user, lifetime, now);
        var opening = sessionPolicy.Open(user, await sessions.RetrieveActiveAsync(user.BusinessId, now, ct),
            TokenHash.Of(token.Token), device, requestContext.IpAddress, lifetime, options.Value.MaxSessions, now);

        await sessions.InsertAsync(opening.Session, ct);
        if (opening.Ended.Count > 0)
        {
            await sessions.UpdateAsync(opening.Ended, ct);
            await securityLog.AddAsync(ESecurityEventType.SessionRevoked, true, user.BusinessId, user.UserName.Value,
                $"{ESessionEndReason.ConcurrentLimit}: {opening.Ended.Count} session(s)", ct);
        }

        await users.UpdateAsync(user, ct);
        await securityLog.AddAsync(ESecurityEventType.LoginSuccess, true, user.BusinessId, user.UserName.Value, null, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return ServiceResults.Success(new LoginResponse
        {
            Token = token.Token,
            TokenExpiresAt = token.ExpiresAt,
            MustChangePassword = false
        });
    }

    public async Task<Result<LoginResponse>> ResendOtp(ResendLoginOtpRequest request, CancellationToken ct)
    {
        var now = Now();
        var challenge = await challenges.RetrieveAsync(request.OtpTracker, ct);
        if (challenge is null)
            return ChallengeExpired();

        try
        {
            if (!await SendCodeAsync(challenge, Device(), now, ct))
                return OtpSendFailed();
        }
        catch (BusinessException exception)
        {
            return ServiceResults.Failed<LoginResponse>(exception, IdentityAdminErrorCodes.LoginRejected);
        }

        await challenges.UpdateAsync(challenge, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceResults.Success(StepResponse(challenge));
    }

    public async Task<Result<bool>> Logout(CancellationToken ct)
    {
        var token = requestContext.AccessToken;
        if (string.IsNullOrWhiteSpace(token))
            return ServiceResults.Success(true);

        var session = await sessions.RetrieveByTokenAsync(TokenHash.Of(token), ct);
        if (session is null || !session.End(ESessionEndReason.LoggedOut, Now()))
            return ServiceResults.Success(true);

        await sessions.UpdateAsync([session], ct);
        await securityLog.AddAsync(ESecurityEventType.Logout, true, session.PanelUserId, null, null, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceResults.Success(true);
    }

    public async Task<Result<bool>> ChangeMyPassword(ChangeMyPasswordRequest request, CancellationToken ct)
    {
        if (requestContext.CurrentUserId is not { } userId)
            return ServiceResults.Unauthorized<bool>();

        var user = await users.RetrieveAsync(userId, ct);
        if (user is null)
            return ServiceResults.Unauthorized<bool>();

        var now = Now();
        try
        {
            user.ChangePassword(request.CurrentPassword, PlainPassword.Of(request.NewPassword), hasher, now);
        }
        catch (BusinessException exception)
        {
            await securityLog.WriteNowAsync(ESecurityEventType.PasswordChangeFailed, false, user.BusinessId,
                user.UserName.Value, exception.Message, ct);
            return ServiceResults.Failed<bool>(exception, IdentityAdminErrorCodes.PanelUserRejected);
        }

        await users.UpdateAsync(user, ct);
        await EndSessionsAsync(user, ESessionEndReason.PasswordChanged, now, ct);
        await securityLog.AddAsync(ESecurityEventType.PasswordChanged, true, user.BusinessId, user.UserName.Value, null, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceResults.Success(true);
    }

    /// <summary>Records the code on the challenge, then sends the SMS. <c>false</c>: the SMS did not go out; nothing is saved.</summary>
    private async Task<bool> SendCodeAsync(LoginChallenge challenge, DeviceFingerprint device, DateTime now, CancellationToken ct)
    {
        var code = otpCodes.Next();
        challenge.SendCode(code, device, now);
        return await sms.SendLoginCodeAsync(challenge.Mobile.Value, code.Value, ct);
    }

    private async Task EndSessionsAsync(PanelUser user, ESessionEndReason reason, DateTime now, CancellationToken ct)
    {
        var ended = sessionPolicy.EndAll(await sessions.RetrieveActiveAsync(user.BusinessId, now, ct), reason, now);
        if (ended.Count == 0)
            return;

        await sessions.UpdateAsync(ended, ct);
        await securityLog.AddAsync(ESecurityEventType.SessionRevoked, true, user.BusinessId, user.UserName.Value,
            $"{reason}: {ended.Count} session(s)", ct);
    }

    private static LoginResponse StepResponse(LoginChallenge challenge) => new()
    {
        OtpTracker = challenge.BusinessId,
        OtpExpireTime = challenge.CodeExpiresAt,
        MustChangePassword = !challenge.CanSendCode,
        MaskedMobile = challenge.Mobile.Masked
    };

    private DeviceFingerprint Device() => DeviceFingerprint.FromUserAgent(requestContext.UserAgent);

    private DateTime Now() => timeProvider.GetLocalNow().DateTime;

    /// <summary>One message for a wrong name, a wrong password and an inactive user.</summary>
    private static Result<LoginResponse> LoginFailed() =>
        ServiceResults.Failure<LoginResponse>(EErrorCategory.Validation, IdentityAdminErrorCodes.LoginFailed,
            IdentityAdminErrorMessages.LoginFailed);

    private static Result<LoginResponse> ChallengeExpired() =>
        ServiceResults.Failed<LoginResponse>(new LoginChallengeExpiredException(), IdentityAdminErrorCodes.LoginRejected);

    private static Result<LoginResponse> OtpSendFailed() =>
        ServiceResults.Failure<LoginResponse>(EErrorCategory.ExternalService, IdentityAdminErrorCodes.OtpSendFailed,
            IdentityAdminErrorMessages.OtpSendFailed);
}
