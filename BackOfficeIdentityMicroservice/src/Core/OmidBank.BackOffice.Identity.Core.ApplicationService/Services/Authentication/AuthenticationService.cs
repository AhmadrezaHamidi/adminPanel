using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.LoginThrottles;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.LoginThrottles;
using OmidBank.BackOffice.Identity.Core.Domain.LoginThrottles.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.DomainService.PanelSessions;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.Common.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Authentication;

/// <summary>
/// Panel login. Step 1 <see cref="Login"/>: throttle (AUTH-01), captcha (AUTH-02), password (bcrypt, CRYP-03) →
/// a <see cref="LoginChallenge"/>. A temporary password (AUTH-03) is changed on the challenge with
/// <see cref="ChangeTemporaryPassword"/>. Step 2 <see cref="VerifyOtp"/>: the SMS code (AUTH-06) → a session
/// (SESS-07 device, SESS-09 concurrent limit) and its session id (cookie only). Every step writes a security event (LOG-02).
/// </summary>
public class AuthenticationService(
    IPanelUsersCommandRepository users,
    ILoginThrottlesCommandRepository throttles,
    ILoginChallengesCommandRepository challenges,
    IPanelSessionsCommandRepository sessions,
    IPanelSessionPolicy sessionPolicy,
    IPanelSessionRevoker sessionRevoker,
    ICaptchaValidator captcha,
    ISmsSender sms,
    IOtpCodeGenerator otpCodes,
    ISessionIdIssuer sessionIds,
    IPasswordHasher hasher,
    ISecurityEventLog securityLog,
    IRequestContext requestContext,
    IOptions<LoginOptions> options,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IOptions<PasswordOptions> passwordOptions) : IAuthenticationService
{
    public async Task<Result<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var now = Now();
        // QA AUT-77: the captcha comes first, so without a solved captcha nobody learns that a user name is throttled.
        if (!await captcha.ValidateAsync(request.CaptchaToken, request.CaptchaValue, ct))
            return ServiceResults.Failure<LoginResponse>(EErrorCategory.Validation, BackOfficeIdentityErrorCodes.CaptchaInvalid,
                BackOfficeIdentityErrorMessages.CaptchaInvalid);

        var throttleKey = LoginThrottle.Normalize(request.UserName);
        var throttle = await throttles.RetrieveAsync(throttleKey, ct);
        try
        {
            throttle?.EnsureAllowed(now);
        }
        catch (LoginThrottledException exception)
        {
            return ServiceResults.Failure<LoginResponse>(EErrorCategory.Business, BackOfficeIdentityErrorCodes.LoginThrottled, exception.Message);
        }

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
            // Domain fix 12 (pentest LOG-04): people sometimes type the password into the user name field, so a
            // name that matches no user is stored masked.
            var loggedName = user is null ? MaskUnknownUserName(request.UserName) : user.UserName.Value;
            await securityLog.AddAsync(ESecurityEventType.LoginFailed, false, user?.Id, loggedName, reason, ct);
            if (locked)
                await securityLog.AddAsync(ESecurityEventType.UserLocked, false, user?.Id, loggedName,
                    $"{throttle.FailedCount} wrong passwords", ct);

            if (!await TrySaveAsync(ct))
                return ServiceResults.Conflict<LoginResponse>();
            return LoginFailed();
        }

        if (throttle is not null)
        {
            throttle.Reset(now);
            await throttles.UpdateAsync(throttle, ct);
        }

        // Password expiry: an old password sends the login through the change-password step, like a temporary one.
        user.RequirePasswordChangeIfExpired(passwordOptions.Value.ToPolicy(), now);
        await users.UpdateAsync(user, ct);

        var device = Device();
        var challenge = LoginChallenge.Open(user, device, now);
        if (challenge.CanSendCode && !await SendCodeAsync(challenge, device, now, ct))
            return OtpSendFailed();

        await challenges.InsertAsync(challenge, ct);
        if (!await TrySaveAsync(ct))
            return ServiceResults.Conflict<LoginResponse>();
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
            await securityLog.WriteNowAsync(ESecurityEventType.PasswordChangeFailed, false, user.Id,
                user.UserName.Value, exception.Message, ct);
            return ServiceResults.Failed<LoginResponse>(exception, BackOfficeIdentityErrorCodes.LoginRejected);
        }

        if (!await SendCodeAsync(challenge, device, now, ct))
            return OtpSendFailed();

        await users.UpdateAsync(user, ct);
        await challenges.UpdateAsync(challenge, ct);
        await sessionRevoker.EndAllAsync(user, ESessionEndReason.PasswordChanged, now, ct);
        await securityLog.AddAsync(ESecurityEventType.PasswordChanged, true, user.Id, user.UserName.Value,
            "temporary password replaced at login", ct);
        if (!await TrySaveAsync(ct))
            return ServiceResults.Conflict<LoginResponse>();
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
            return ServiceResults.Failed<LoginResponse>(exception, BackOfficeIdentityErrorCodes.LoginRejected);
        }

        await challenges.UpdateAsync(challenge, ct);
        if (verification != ELoginChallengeVerification.Verified)
        {
            var locked = verification == ELoginChallengeVerification.Locked;
            await securityLog.AddAsync(ESecurityEventType.OtpFailed, false, challenge.PanelUserId, null,
                locked ? $"{LoginChallenge.MaxFails} wrong codes, challenge locked" : $"wrong code {challenge.Fails}", ct);
            if (!await TrySaveAsync(ct))
                return ServiceResults.Conflict<LoginResponse>();
            return locked
                ? ServiceResults.Failure<LoginResponse>(EErrorCategory.Business, BackOfficeIdentityErrorCodes.OtpLocked, BackOfficeIdentityErrorMessages.OtpLocked)
                : ServiceResults.Failure<LoginResponse>(EErrorCategory.Validation, BackOfficeIdentityErrorCodes.OtpWrong, BackOfficeIdentityErrorMessages.OtpWrong);
        }

        // Read again: the user may have been deactivated, or got a new password, since the password step.
        var user = await users.RetrieveAsync(challenge.PanelUserId, ct);
        if (user is null || !user.IsActive || user.MustChangePassword)
        {
            await securityLog.AddAsync(ESecurityEventType.LoginFailed, false, challenge.PanelUserId, user?.UserName.Value,
                "user changed during login", ct);
            if (!await TrySaveAsync(ct))
                return ServiceResults.Conflict<LoginResponse>();
            return LoginFailed();
        }

        var lifetime = options.Value.SessionLifetime;
        var issued = sessionIds.Issue(lifetime, now);
        var opening = sessionPolicy.Open(user, await sessions.RetrieveActiveAsync(user.Id, now, ct),
            TokenHash.Of(issued.SessionId), device, requestContext.IpAddress, lifetime, options.Value.MaxSessions, now);

        await sessions.InsertAsync(opening.Session, ct);
        if (opening.Ended.Count > 0)
        {
            await sessions.UpdateAsync(opening.Ended, ct);
            await securityLog.AddAsync(ESecurityEventType.SessionRevoked, true, user.Id, user.UserName.Value,
                $"{ESessionEndReason.ConcurrentLimit}: {opening.Ended.Count} session(s)", ct);
        }

        await users.UpdateAsync(user, ct);
        await securityLog.AddAsync(ESecurityEventType.LoginSuccess, true, user.Id, user.UserName.Value, null, ct);
        if (!await TrySaveAsync(ct))
            return ServiceResults.Conflict<LoginResponse>();

        return ServiceResults.Success(new LoginResponse
        {
            SessionId = issued.SessionId,
            SessionExpiresAt = issued.ExpiresAt,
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
            return ServiceResults.Failed<LoginResponse>(exception, BackOfficeIdentityErrorCodes.LoginRejected);
        }

        await challenges.UpdateAsync(challenge, ct);
        if (!await TrySaveAsync(ct))
            return ServiceResults.Conflict<LoginResponse>();
        return ServiceResults.Success(StepResponse(challenge));
    }

    public async Task<Result<bool>> Logout(CancellationToken ct)
    {
        var sessionId = requestContext.SessionId;
        if (!sessionIds.IsWellFormed(sessionId))
            return ServiceResults.Success(true);

        var session = await sessions.RetrieveByTokenAsync(TokenHash.Of(sessionId!), ct);
        if (session is null || !session.End(ESessionEndReason.LoggedOut, Now()))
            return ServiceResults.Success(true);

        await sessions.UpdateAsync([session], ct);
        await securityLog.AddAsync(ESecurityEventType.Logout, true, session.PanelUserId, null, null, ct);
        if (!await TrySaveAsync(ct))
            return ServiceResults.Conflict<bool>();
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
            await securityLog.WriteNowAsync(ESecurityEventType.PasswordChangeFailed, false, user.Id,
                user.UserName.Value, exception.Message, ct);
            return ServiceResults.Failed<bool>(exception, BackOfficeIdentityErrorCodes.PanelUserRejected);
        }

        await users.UpdateAsync(user, ct);
        await sessionRevoker.EndAllAsync(user, ESessionEndReason.PasswordChanged, now, ct);
        await securityLog.AddAsync(ESecurityEventType.PasswordChanged, true, user.Id, user.UserName.Value, null, ct);
        if (!await TrySaveAsync(ct))
            return ServiceResults.Conflict<bool>();
        return ServiceResults.Success(true);
    }

    public async Task<Result<int>> StepUp(StepUpRequest request, CancellationToken ct)
    {
        if (requestContext.CurrentUserId is not { } userId || !sessionIds.IsWellFormed(requestContext.SessionId))
            return ServiceResults.Unauthorized<int>();

        var validity = options.Value.StepUpValidity;
        if (validity <= TimeSpan.Zero)
            return ServiceResults.Success(int.MaxValue); // step-up turned off

        var user = await users.RetrieveAsync(userId, ct);
        var session = await sessions.RetrieveByTokenAsync(TokenHash.Of(requestContext.SessionId!), ct);
        if (user is null || session is null)
            return ServiceResults.Unauthorized<int>();

        // The same progressive delay as the login, on its own key, so guessing here is as slow as at the login.
        var now = Now();
        var throttleKey = LoginThrottle.Normalize($"stepup:{userId:N}");
        var throttle = await throttles.RetrieveAsync(throttleKey, ct);
        try
        {
            throttle?.EnsureAllowed(now);
        }
        catch (LoginThrottledException exception)
        {
            return ServiceResults.Failure<int>(EErrorCategory.Business, BackOfficeIdentityErrorCodes.LoginThrottled, exception.Message);
        }

        if (!user.VerifyPassword(request.Password, hasher))
        {
            var isNew = throttle is null;
            throttle ??= LoginThrottle.Start(throttleKey, now);
            var locked = throttle.RecordFailure(now);
            if (isNew)
                await throttles.InsertAsync(throttle, ct);
            else
                await throttles.UpdateAsync(throttle, ct);

            await securityLog.AddAsync(ESecurityEventType.StepUpFailed, false, user.Id, user.UserName.Value, "wrong password", ct);
            if (locked && session.End(ESessionEndReason.RevokedByAdmin, now))
                await sessions.UpdateAsync([session], ct);

            if (!await TrySaveAsync(ct))
                return ServiceResults.Conflict<int>();
            return ServiceResults.Failure<int>(EErrorCategory.Validation, BackOfficeIdentityErrorCodes.PanelUserRejected,
                new PasswordCurrentWrongException().Message);
        }

        if (throttle is not null)
        {
            throttle.Reset(now);
            await throttles.UpdateAsync(throttle, ct);
        }

        session.MarkStepUp(validity, now);
        await sessions.UpdateAsync([session], ct);
        await securityLog.AddAsync(ESecurityEventType.StepUpSucceeded, true, user.Id, user.UserName.Value, null, ct);
        if (!await TrySaveAsync(ct))
            return ServiceResults.Conflict<int>();
        return ServiceResults.Success((int)validity.TotalSeconds);
    }

    /// <summary>
    /// Domain fix 1 (concurrency): every row this service changes has a RowVersion, so two parallel requests that read
    /// the same challenge or throttle cannot both save. The loser gets a conflict, not a 500, and its guess is not
    /// counted as tried: a wrong code and a right one fail the same way, so the answer tells nothing.
    /// Two first failures for a new user name race on the throttle's unique key the same way.
    /// </summary>
    private async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }
        catch (Exception exception) when (exception is ConcurrencyConflictException or DuplicateRecordException)
        {
            return false;
        }
    }

    /// <summary>Records the code on the challenge, then sends the SMS. <c>false</c>: the SMS did not go out; nothing is saved.</summary>
    private async Task<bool> SendCodeAsync(LoginChallenge challenge, DeviceFingerprint device, DateTime now, CancellationToken ct)
    {
        var code = otpCodes.Next();
        challenge.SendCode(code, device, now);
        return await sms.SendLoginCodeAsync(challenge.Mobile.Value, code.Value, ct);
    }

    private static LoginResponse StepResponse(LoginChallenge challenge) => new()
    {
        OtpTracker = challenge.Id,
        OtpExpireTime = challenge.CodeExpiresAt,
        MustChangePassword = !challenge.CanSendCode,
        MaskedMobile = challenge.Mobile.Masked
    };

    private DeviceFingerprint Device() => DeviceFingerprint.FromUserAgent(requestContext.UserAgent);

    private DateTime Now() => timeProvider.GetLocalNow().DateTime;

    /// <summary>
    /// Domain fix 12 (پنتست LOG-04): نام کاربری‌ای که به هیچ کاربری نمی‌خورد ممکن است رمزی باشد که اشتباهی در فیلد نام
    /// تایپ شده، پس فقط دو کاراکتر اول و طول ذخیره می‌شود، مثلاً <c>ab***(9)</c>: برای دیدن الگوی حمله کافی است ولی رمز
    /// را لو نمی‌دهد. ورودی خالی <c>null</c> است.
    /// </summary>
    internal static string? MaskUnknownUserName(string? userName)
    {
        var text = userName?.Trim();
        if (string.IsNullOrEmpty(text))
            return null;

        return text.Length <= 2 ? $"***({text.Length})" : $"{text[..2]}***({text.Length})";
    }

    /// <summary>یک پیام برای نام اشتباه، رمز اشتباه و کاربر غیرفعال، تا از پاسخ نتوان فهمید کدام بوده.</summary>
    private static Result<LoginResponse> LoginFailed() =>
        ServiceResults.Failure<LoginResponse>(EErrorCategory.Validation, BackOfficeIdentityErrorCodes.LoginFailed,
            BackOfficeIdentityErrorMessages.LoginFailed);

    private static Result<LoginResponse> ChallengeExpired() =>
        ServiceResults.Failed<LoginResponse>(new LoginChallengeExpiredException(), BackOfficeIdentityErrorCodes.LoginRejected);

    private static Result<LoginResponse> OtpSendFailed() =>
        ServiceResults.Failure<LoginResponse>(EErrorCategory.ExternalService, BackOfficeIdentityErrorCodes.OtpSendFailed,
            BackOfficeIdentityErrorMessages.OtpSendFailed);
}
