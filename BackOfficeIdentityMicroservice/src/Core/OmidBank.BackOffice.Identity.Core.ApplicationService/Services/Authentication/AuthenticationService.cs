using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.LoginThrottles;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.OtpThrottles;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Notices;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.LoginThrottles;
using OmidBank.BackOffice.Identity.Core.Domain.LoginThrottles.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.OtpThrottles;
using OmidBank.BackOffice.Identity.Core.Domain.OtpThrottles.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.DomainService.PanelSessions;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.Common.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Authentication;

/// <summary>
/// Panel login. Step 1 <see cref="Login"/>: throttle (AUTH-01), captcha (AUTH-02), password (bcrypt, CRYP-03) →
/// a <see cref="LoginChallenge"/> and the SMS code. Step 2 <see cref="VerifyOtp"/>: the SMS code (AUTH-06) → a session
/// (SESS-07 device, SESS-09 concurrent limit) and its session id (cookie only). A temporary or expired password
/// (AUTH-03) is changed only after the right code (login review item 3: knowing the password is not enough to set a new
/// one without the user's phone): <see cref="VerifyOtp"/> then answers MustChangePassword without a session, and
/// <see cref="ChangeTemporaryPassword"/> changes it on the same challenge and opens the session.
/// Every step writes a security event (LOG-02).
/// <para>
/// Per user, across challenges (<see cref="OtpThrottle"/>): too many wrong codes lock the SMS step for a while, even
/// with the right password, and the login SMS per day are capped. Only a full login (a session opened) resets them.
/// </para>
/// </summary>
public class AuthenticationService(
    IPanelUsersCommandRepository users,
    ILoginThrottlesCommandRepository throttles,
    ILoginChallengesCommandRepository challenges,
    IPanelSessionsCommandRepository sessions,
    IPanelSessionPolicy sessionPolicy,
    IPanelSessionRevoker sessionRevoker,
    ICaptchaValidator captcha,
    ILoginSprayGuard sprayGuard,
    ISmsSender sms,
    IOtpCodeGenerator otpCodes,
    ISessionIdIssuer sessionIds,
    IPasswordHasher hasher,
    ISecurityEventLog securityLog,
    IRequestContext requestContext,
    IOptions<LoginOptions> options,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IOptions<PasswordOptions> passwordOptions,
    IOtpThrottlesCommandRepository otpThrottles,
    IUserNotifier notifier) : IAuthenticationService
{
    public async Task<Result<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var now = Now();
        // QA AUT-77: the captcha comes first, so without a solved captcha nobody learns that a user name is throttled.
        if (!await captcha.ValidateAsync(request.CaptchaToken, request.CaptchaValue, ct))
            return ServiceResults.Failure<LoginResponse>(EErrorCategory.Validation, BackOfficeIdentityErrorCodes.CaptchaInvalid,
                BackOfficeIdentityErrorMessages.CaptchaInvalid);

        // Password spraying: one IP that failed for many different user names is stopped before any password is tried.
        if (await sprayGuard.IsLockedAsync(requestContext.IpAddress, ct))
        {
            await securityLog.WriteNowAsync(ESecurityEventType.IpLocked, false, null, MaskUnknownUserName(request.UserName),
                "many different user names failed from this IP", ct);
            return ServiceResults.Failure<LoginResponse>(EErrorCategory.Business, BackOfficeIdentityErrorCodes.LoginThrottled,
                "تلاش ناموفق از این آدرس زیاد بود؛ چند دقیقهٔ دیگر دوباره امتحان کنید.");
        }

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
        var temporaryExpired = user?.IsTemporaryPasswordExpired(now) == true;
        if (user is null || !passwordRight || temporaryExpired || !user.IsActive)
        {
            var isNew = throttle is null;
            throttle ??= LoginThrottle.Start(throttleKey, now);
            var locked = throttle.RecordFailure(now);
            if (isNew)
                await throttles.InsertAsync(throttle, ct);
            else
                await throttles.UpdateAsync(throttle, ct);

            var reason = user is null ? "unknown user name" : !passwordRight ? "wrong password"
                : temporaryExpired ? "temporary password expired" : "inactive user";
            // Domain fix 12 (pentest LOG-04): people sometimes type the password into the user name field, so a
            // name that matches no user is stored masked.
            var loggedName = user is null ? MaskUnknownUserName(request.UserName) : user.UserName.Value;
            await securityLog.AddAsync(ESecurityEventType.LoginFailed, false, user?.Id, loggedName, reason, ct);
            await sprayGuard.RecordFailureAsync(requestContext.IpAddress, throttleKey, ct);
            if (locked)
                await securityLog.AddAsync(ESecurityEventType.UserLocked, false, user?.Id, loggedName,
                    $"{throttle.FailedCount} wrong passwords", ct);

            if (!await TrySaveAsync(ct))
                return ServiceResults.Conflict<LoginResponse>();
            return LoginFailed();
        }

        // The right password does not reset the user's OTP counters; a locked SMS step stays locked.
        var otp = await OtpThrottleOf(user.Id, now, ct);
        if (otp.Throttle.IsLocked(now))
            return await OtpUserLockedAsync(otp.Throttle, user.Id, now, ct);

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
        // The code goes out for every user, a temporary password too: the password change comes after the code.
        if (await SendCodeAsync(challenge, otp, device, now, ct) is { } notSent)
            return notSent;

        await challenges.InsertAsync(challenge, ct);
        if (!await TrySaveAsync(ct))
            return ServiceResults.Conflict<LoginResponse>();
        return ServiceResults.Success(StepResponse(challenge));
    }

    /// <summary>
    /// Only after <see cref="VerifyOtp"/> took the right code and answered MustChangePassword: replaces the temporary or
    /// expired password, ends the user's other sessions and opens this one. Without the code it is refused
    /// (<see cref="LoginOtpRequiredException"/>).
    /// </summary>
    public async Task<Result<LoginResponse>> ChangeTemporaryPassword(LoginChangePasswordRequest request, CancellationToken ct)
    {
        var now = Now();
        var challenge = await challenges.RetrieveAsync(request.OtpTracker, ct);
        var user = challenge is null ? null : await users.RetrieveAsync(challenge.PanelUserId, ct);
        if (challenge is null || user is null)
            return ChallengeExpired();

        // Read again after the code step: the user may have been deactivated since.
        if (!user.IsActive)
        {
            await securityLog.AddAsync(ESecurityEventType.LoginFailed, false, user.Id, user.UserName.Value,
                "user changed during login", ct);
            if (!await TrySaveAsync(ct))
                return ServiceResults.Conflict<LoginResponse>();
            return LoginFailed();
        }

        var device = Device();
        try
        {
            challenge.MarkPasswordChanged(device, now);
            user.ReplaceTemporaryPassword(PlainPassword.Of(request.NewPassword), hasher, now);
        }
        catch (BusinessException exception)
        {
            await securityLog.WriteNowAsync(ESecurityEventType.PasswordChangeFailed, false, user.Id,
                user.UserName.Value, exception.Message, ct);
            return ServiceResults.Failed<LoginResponse>(exception, BackOfficeIdentityErrorCodes.LoginRejected);
        }

        await users.UpdateAsync(user, ct);
        await challenges.UpdateAsync(challenge, ct);
        await sessionRevoker.EndAllAsync(user, ESessionEndReason.PasswordChanged, now, ct);
        await securityLog.AddAsync(ESecurityEventType.PasswordChanged, true, user.Id, user.UserName.Value,
            "temporary password replaced at login", ct);
        // Saved before the session opens: the PasswordChanged event handler (EndSessionsOnPanelUserChange) ends every
        // session of the user when this save runs, so the new session must come after it. Every earlier session is ended
        // by now, so none counts against Login:MaxSessions.
        if (!await TrySaveAsync(ct))
            return ServiceResults.Conflict<LoginResponse>();
        return await OpenSessionAsync(user, [], device, now, ct);
    }

    public async Task<Result<LoginResponse>> VerifyOtp(LoginOtpRequest request, CancellationToken ct)
    {
        var now = Now();
        var challenge = await challenges.RetrieveAsync(request.OtpTracker, ct);
        if (challenge is null)
            return ChallengeExpired();

        // Checked before the code, so a locked user's guesses are neither tried nor counted.
        var otp = await OtpThrottleOf(challenge.PanelUserId, now, ct);
        if (otp.Throttle.IsLocked(now))
            return await OtpUserLockedAsync(otp.Throttle, challenge.PanelUserId, now, ct);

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
        if (verification is ELoginChallengeVerification.Wrong or ELoginChallengeVerification.Locked)
        {
            var locked = verification == ELoginChallengeVerification.Locked;
            var userLocked = otp.Throttle.RecordWrongCode(OtpPolicy, now);
            await StoreAsync(otp, ct);
            await securityLog.AddAsync(ESecurityEventType.OtpFailed, false, challenge.PanelUserId, null,
                locked ? $"{LoginChallenge.MaxFails} wrong codes, challenge locked" : $"wrong code {challenge.Fails}", ct);
            if (userLocked)
                await LogOtpLockedAsync(challenge.PanelUserId,
                    $"{OtpPolicy.MaxWrongCodes} wrong codes in {OtpPolicy.WrongCodesWindow.TotalMinutes:0} min, locked {OtpPolicy.LockDuration.TotalMinutes:0} min", ct);
            if (!await TrySaveAsync(ct))
                return ServiceResults.Conflict<LoginResponse>();
            if (userLocked)
                return OtpRefused(new OtpUserLockedException((int)Math.Ceiling(OtpPolicy.LockDuration.TotalMinutes)),
                    BackOfficeIdentityErrorCodes.OtpUserLocked, otp.Throttle, now);
            return locked
                ? ServiceResults.Failure<LoginResponse>(EErrorCategory.Business, BackOfficeIdentityErrorCodes.OtpLocked, BackOfficeIdentityErrorMessages.OtpLocked)
                : ServiceResults.Failure<LoginResponse>(EErrorCategory.Validation, BackOfficeIdentityErrorCodes.OtpWrong, BackOfficeIdentityErrorMessages.OtpWrong);
        }

        // Read again: the user may have been deactivated, or got a new password, since the password step.
        var user = await users.RetrieveAsync(challenge.PanelUserId, ct);
        var mustChange = verification == ELoginChallengeVerification.PasswordChangeRequired;
        if (user is null || !user.IsActive || user.MustChangePassword != mustChange)
        {
            await securityLog.AddAsync(ESecurityEventType.LoginFailed, false, challenge.PanelUserId, user?.UserName.Value,
                "user changed during login", ct);
            if (!await TrySaveAsync(ct))
                return ServiceResults.Conflict<LoginResponse>();
            return LoginFailed();
        }

        // The right code, but the temporary password comes next: no session yet, the same tracker goes to
        // login/change-password.
        if (mustChange)
        {
            if (!await TrySaveAsync(ct))
                return ServiceResults.Conflict<LoginResponse>();
            return ServiceResults.Success(StepResponse(challenge));
        }

        return await OpenSessionAsync(user, await sessions.RetrieveActiveAsync(user.Id, now, ct), device, now, ct);
    }

    public async Task<Result<LoginResponse>> ResendOtp(ResendLoginOtpRequest request, CancellationToken ct)
    {
        var now = Now();
        var challenge = await challenges.RetrieveAsync(request.OtpTracker, ct);
        if (challenge is null)
            return ChallengeExpired();

        try
        {
            if (await SendCodeAsync(challenge, await OtpThrottleOf(challenge.PanelUserId, now, ct), Device(), now, ct) is { } notSent)
                return notSent;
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
        await notifier.PasswordChangedAsync(user, ct);
        return ServiceResults.Success(true);
    }

    /// <summary>Opens the session (SESS-07 device, SESS-09 concurrent limit), records the login and saves everything.</summary>
    private async Task<Result<LoginResponse>> OpenSessionAsync(PanelUser user, IReadOnlyCollection<PanelSession> activeSessions,
        DeviceFingerprint device, DateTime now, CancellationToken ct)
    {
        var lifetime = options.Value.SessionLifetime;
        var issued = sessionIds.Issue(lifetime, now);
        var opening = sessionPolicy.Open(user, activeSessions, TokenHash.Of(issued.SessionId), device,
            requestContext.IpAddress, lifetime, options.Value.MaxSessions, now);

        await sessions.InsertAsync(opening.Session, ct);
        if (opening.Ended.Count > 0)
        {
            await sessions.UpdateAsync(opening.Ended, ct);
            await securityLog.AddAsync(ESecurityEventType.SessionRevoked, true, user.Id, user.UserName.Value,
                $"{ESessionEndReason.ConcurrentLimit}: {opening.Ended.Count} session(s)", ct);
        }

        // A full login (a session opened) resets the user's OTP counters; the right password or code alone does not.
        var otp = await OtpThrottleOf(user.Id, now, ct);
        if (!otp.IsNew)
        {
            otp.Throttle.Reset(now);
            await StoreAsync(otp, ct);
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

    /// <summary>
    /// Records the code on the challenge and the SMS on the user's <see cref="OtpThrottle"/>, then sends the SMS.
    /// <c>null</c>: sent. Otherwise the failure to return (user locked, daily SMS limit, SMS not sent); nothing is saved.
    /// </summary>
    private async Task<Result<LoginResponse>?> SendCodeAsync(LoginChallenge challenge, (OtpThrottle Throttle, bool IsNew) otp,
        DeviceFingerprint device, DateTime now, CancellationToken ct)
    {
        var code = otpCodes.Next();
        challenge.SendCode(code, device, now);
        bool lastToday;
        try
        {
            lastToday = otp.Throttle.RecordSms(OtpPolicy, now);
        }
        catch (OtpUserLockedException)
        {
            return await OtpUserLockedAsync(otp.Throttle, challenge.PanelUserId, now, ct);
        }
        catch (OtpDailySmsLimitException exception)
        {
            await securityLog.WriteNowAsync(ESecurityEventType.OtpFailed, false, challenge.PanelUserId, null,
                "daily SMS limit, code not sent", ct);
            return OtpRefused(exception, BackOfficeIdentityErrorCodes.OtpDailySmsLimit, otp.Throttle, now);
        }

        if (!await sms.SendLoginCodeAsync(challenge.Mobile.Value, code.Value, ct))
            return OtpSendFailed();

        await StoreAsync(otp, ct);
        if (lastToday)
            await LogOtpLockedAsync(challenge.PanelUserId, $"daily SMS limit {OtpPolicy.MaxSmsPerDay} reached", ct);
        return null;
    }

    private OtpThrottlePolicy OtpPolicy => options.Value.ToOtpPolicy();

    private async Task<(OtpThrottle Throttle, bool IsNew)> OtpThrottleOf(Guid panelUserId, DateTime now, CancellationToken ct) =>
        await otpThrottles.RetrieveAsync(panelUserId, ct) is { } existing
            ? (existing, false)
            : (OtpThrottle.Start(panelUserId, now), true);

    /// <summary>Two first counts for a user race on the unique PanelUserId; the loser gets a conflict (<see cref="TrySaveAsync"/>).</summary>
    private Task StoreAsync((OtpThrottle Throttle, bool IsNew) otp, CancellationToken ct) =>
        otp.IsNew ? otpThrottles.InsertAsync(otp.Throttle, ct) : otpThrottles.UpdateAsync(otp.Throttle, ct);

    /// <summary>A step refused because the user's SMS step is locked; the refusal itself is logged (nothing else is saved).</summary>
    private async Task<Result<LoginResponse>> OtpUserLockedAsync(OtpThrottle throttle, Guid panelUserId, DateTime now, CancellationToken ct)
    {
        await securityLog.WriteNowAsync(ESecurityEventType.OtpFailed, false, panelUserId, null, "OTP locked for the user, refused", ct);
        var minutes = (int)Math.Ceiling((throttle.LockedUntil!.Value - now).TotalMinutes);
        return OtpRefused(new OtpUserLockedException(minutes), BackOfficeIdentityErrorCodes.OtpUserLocked, throttle, now);
    }

    /// <summary>The lock (or the full daily SMS cap) as a security event, with the user name masked.</summary>
    private async Task LogOtpLockedAsync(Guid panelUserId, string reason, CancellationToken ct)
    {
        var user = await users.RetrieveAsync(panelUserId, ct);
        await securityLog.AddAsync(ESecurityEventType.OtpLocked, false, panelUserId, MaskUnknownUserName(user?.UserName.Value), reason, ct);
    }

    /// <summary>The standard failure envelope; <see cref="LoginResponse.RetryAfterSeconds"/> becomes the Retry-After header only.</summary>
    private Result<LoginResponse> OtpRefused(BusinessException exception, string code, OtpThrottle throttle, DateTime now) => new()
    {
        IsSuccess = false,
        Data = new LoginResponse { RetryAfterSeconds = throttle.RetryAfterSeconds(OtpPolicy, now) },
        Error = new ApiError(EErrorCategory.Business, code, exception.Message)
    };

    private static LoginResponse StepResponse(LoginChallenge challenge) => new()
    {
        OtpTracker = challenge.Id,
        // After the right code (temporary password next) there is no code to wait for.
        OtpExpireTime = challenge.Status == ELoginChallengeStatus.CodeVerified ? null : challenge.CodeExpiresAt,
        MustChangePassword = challenge.RequiresPasswordChange,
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
