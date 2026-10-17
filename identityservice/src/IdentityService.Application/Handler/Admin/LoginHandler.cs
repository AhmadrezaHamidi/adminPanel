using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using IdentityService.Domain.Models;
using Microsoft.AspNetCore.Http;
using OmidBank.Common;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Cache;
using OmidBank.Common.Cookie;
using OmidBank.Common.Interface;
using OmidBank.Common.JwtHelper;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Handler.Admin;

/// <summary>
/// R1 — ورود به پنل. تغییرات نسبت به نسخهٔ قبلی:
///   - کپچا قبل از مقایسه پاک می‌شود (یک‌بارمصرف حتی وقتی اشتباه است)
///   - قفل موقت بعد از چند تلاش ناموفق (ILoginAttemptLimiter)
///   - کاربر غیرفعال وارد نمی‌شود؛ پیام خطا با «رمز اشتباه» یکی است تا وجود حساب لو نرود
///   - نسخهٔ دسترسی نشست ثبت می‌شود تا بعد از تغییر دسترسی، نشست باطل شود (R9)
///   - ورود موفق/ناموفق در لاگ امنیتی ثبت می‌شود
///   - SetTokenCookie دیگر async بی‌استفاده نیست
/// </summary>
public sealed class LoginHandler(
    IUserRepository userRepository,
    IPanelUserRepository panelUserRepository,
    IJwtService jwtService,
    IHttpContextAccessor httpContextAccessor,
    IRedisCacheManager redisCacheManager,
    IActiveTokenRepository activeTokenRepository,
    IPasswordHasher passwordHasher,
    IPanelSessionStore sessions,
    ILoginAttemptLimiter attemptLimiter,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IBaseHandler<LoginQuery, BaseMessageResponse<LoginResponse>>
{
    public const string LockedMessage = "به‌دلیل تلاش‌های ناموفق، ورود موقتاً مسدود است. بعداً دوباره تلاش کنید.";
    public const string InvalidCaptchaMessage = "کد امنیتی اشتباه یا منقضی است.";

    public async Task<BaseMessageResponse<LoginResponse>> Handle(LoginQuery query, CancellationToken cancellationToken)
    {
        // ۱. قفل موقت
        if (attemptLimiter.IsLocked(query.Username))
            return Fail(LockedMessage);

        // ۲. کپچا: اول پاک، بعد مقایسه (یک‌بارمصرف)
        var captchaKey = string.Format(CacheKey.AdminCaptcha, query.CaptchaToken);
        var storedCaptcha = redisCacheManager.Read(captchaKey);
        redisCacheManager.Remove(captchaKey);
        if (string.IsNullOrEmpty(storedCaptcha) ||
            !string.Equals(storedCaptcha, query.CaptchaValue?.Trim(), StringComparison.OrdinalIgnoreCase))
            return Fail(InvalidCaptchaMessage);

        // ۳. نام کاربری و رمز
        // مثل نسخهٔ فعلی پروژه: خواندن کاربر پنل با EF (بدون SP). user.Id همان PanelUser.Id است.
        var user = await userRepository.CheckPanelUserByUserNameAsync(query.Username, cancellationToken);
        if (user is not null && !passwordHasher.Verify(query.Password, user.Password))
            user = null;
        var state = user is null ? null : await panelUserRepository.GetAccessStateAsync(user.Id, cancellationToken);

        if (user is null || state is null || !state.IsActive)
        {
            attemptLimiter.RegisterFailure(query.Username);
            await audit.RecordAsync(SecurityAuditActions.LoginFailed, "PanelUser", user?.Id.ToString() ?? query.Username,
                null, new { query.Username, Reason = state is { IsActive: false } ? "inactive" : "credentials" }, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return MessageResponse.GenerateMessageResponse<LoginResponse>(EResponseStatusCode.InvalidPassword);
        }

        // ۴. توکن (همان Claimهای قبلی)
        var roleMenuClaimPayload = user.RoleMenuModels
            .Where(o => !string.IsNullOrEmpty(o.MenuUrl))
            .Select(o => new { o.MenuUrl })
            .Distinct()
            .ToList();

        var token = jwtService.GenerateAsync(
            user.Id,
            user.UserName,
            JsonSerializer.Serialize(user.RoleMenuModels.Select(o => o.RoleId).Distinct(), JsonHelper.JsonCamelCaseOption()),
            JsonSerializer.Serialize(user.RoleMenuModels.Select(o => o.RoleTitle).Distinct(), JsonHelper.JsonCamelCaseOption()),
            JsonSerializer.Serialize(roleMenuClaimPayload, JsonHelper.JsonCamelCaseOption()));

        var http = httpContextAccessor.HttpContext;
        var now = clock.GetUtcNow();

        var activeToken = ActiveTokenModel.CreateToken(
            token: token,
            mobileNumber: user.MobileNumber,
            deviceInfo: query.RequestInfo?.DeviceInfo,
            version: query.RequestInfo?.Version,
            ip: query.RequestInfo?.IP ?? http?.Connection.RemoteIpAddress?.ToString(),
            timeStamp: now.AddDays(1).ToUnixTimeMilliseconds());   // مثل نسخهٔ فعلی: زمان انقضا به میلی‌ثانیه (IsTokenActiveAsync همین را مقایسه می‌کند)

        await activeTokenRepository.InsertTokenAsync(activeToken, cancellationToken);
        await panelUserRepository.TouchLastLoginAsync(user.Id, now.UtcDateTime, cancellationToken);
        await audit.RecordAsync(SecurityAuditActions.LoginSucceeded, "PanelUser", user.Id.ToString(), null, null,
            cancellationToken, actorIdOverride: user.Id);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // ۵. نشست + کوکی
        sessions.Save(token, user.Id, state.PermissionVersion);
        attemptLimiter.Reset(query.Username);
        SetTokenCookie(token);

        // مثل نسخهٔ فعلی پروژه: توکن هم در کوکی HttpOnly و هم در بدنه برمی‌گردد (فرانت فعلی از بدنه می‌خواند).
        return MessageResponse.GenerateMessageResponse(EResponseStatusCode.DoneSuccessfully, new LoginResponse { Token = token });
    }

    private void SetTokenCookie(string token)
    {
        var http = httpContextAccessor.HttpContext;
        if (http is null) return;

        var isHttps = http.Request.IsHttps;
        http.Response.Cookies.Append(CookieKey.Token, token, new CookieOptions
        {
            HttpOnly = true,
            Expires = clock.GetUtcNow().AddDays(1),
            Path = "/",
            // HTTPS واقعی: Secure + SameSite=None (cross-site). توسعه روی HTTP: Lax (Vite same-origin پروکسی می‌کند).
            Secure = isHttps,
            SameSite = isHttps ? SameSiteMode.None : SameSiteMode.Lax,
        });

        redisCacheManager.Write(string.Format(CacheKey.TosanUserSessionId, token), token, ECacheTime.OneDay);
    }

    private static BaseMessageResponse<LoginResponse> Fail(string message)
    {
        // همان کد وضعیت نسخهٔ فعلی برای کپچای اشتباه (InvalidPassword)، فقط با پیام دقیق‌تر
        var response = MessageResponse.GenerateMessageResponse<LoginResponse>(EResponseStatusCode.InvalidPassword);
        response.Message = message;
        return response;
    }
}

/// <remarks>
/// عمداً record با init property (نه record موقعیتی): ASP.NET Core برای record موقعیتیِ دارای Attribute اعتبارسنجی
/// که از بدنهٔ درخواست Bind می‌شود خطای 500 می‌دهد و ورود به پنل از کار می‌افتاد (در اجرای واقعی پیدا شد).
/// </remarks>
public sealed record LoginQuery : BaseQuery<BaseMessageResponse<LoginResponse>>
{
    [Required]
    public string Username { get; init; } = null!;

    [Required]
    public string Password { get; init; } = null!;

    [Required]
    public Guid CaptchaToken { get; init; }

    [Required]
    public string CaptchaValue { get; init; } = null!;
}

public sealed class LoginResponse
{
    public string? Token { get; set; }

    public string? OtpTracker { get; set; }

    public DateTime? OtpExpireTime { get; set; }
}
