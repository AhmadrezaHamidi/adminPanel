using Amazon.Runtime.Internal.Transform;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.IRepositories;
using IdentityService.Domain.Models;
using IdentityService.Domain.Models.User;
using IdentityService.Domain.Services.UserManagementPanel;
using IdentityService.Application.Handler.Admin.UserManagementPanel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Cache;
using OmidBank.Common.Cookie;
using OmidBank.Common.Cryptography;
using OmidBank.Common.Interface;
using OmidBank.Common.JwtHelper;
using System.Security.Cryptography;
using System.Text.Json;
using XAct;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Handler.Admin;

public sealed class LoginHandler : IBaseHandler<LoginQuery, BaseMessageResponse<LoginResponse>>,
    IBaseHandler<LoginTotpQuery, BaseMessageResponse<LoginResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IJwtService _jwtService;
    private readonly IAdminHandlerUtility _handlerUtility;
    private readonly IWebHostEnvironment _env;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IRedisCacheManager _redisCacheManager;
    private readonly IActiveTokenRepository activeTokenRepository;
    private readonly IUnitOfWork unitOfWork;
    private readonly IPanelAccessControlRepository _panelRepository;
    private readonly IConfiguration _configuration;

    public LoginHandler(IConfiguration configuration, IUserRepository userRepository, IJwtService jwtService,
        IAdminHandlerUtility handlerUtility, IWebHostEnvironment env, IHttpContextAccessor httpContextAccessor,
        IRedisCacheManager redisCacheManager, IActiveTokenRepository activeTokenRepository, IUnitOfWork unitOfWork,
        IPanelAccessControlRepository panelRepository)
    {
        _panelRepository = panelRepository;
        _configuration = configuration;
        _userRepository = userRepository;
        _jwtService = jwtService;
        _handlerUtility = handlerUtility;
        _env = env;
        _httpContextAccessor = httpContextAccessor;
        _redisCacheManager = redisCacheManager;
        this.activeTokenRepository = activeTokenRepository;
        this.unitOfWork = unitOfWork;
        _captchaDevBypass = env.IsDevelopment() ? configuration["Captcha:DevBypass"] : null;
    }

    /// <summary>فقط در Development: مقدار «Captcha:DevBypass» به‌جای کپچا قبول می‌شود (تست خودکار scripts/Test-PanelAccess.ps1).</summary>
    private readonly string? _captchaDevBypass;

    public async Task<BaseMessageResponse<LoginResponse>> Handle(LoginQuery query, CancellationToken cancellationToken)
    {
        // ۰. Rate limit بر اساس نام کاربری (پنتست WSTG-AUTH-01): پنجرهٔ ۲۰ دقیقه، تأخیر پلکانی
        var failKey = $"Admin:LoginFail:{query.Username.Trim().ToLowerInvariant()}";
        var fail = _redisCacheManager.Read<LoginFail>(failKey);
        if (fail != null && DateTime.Now - fail.FirstAt > TimeSpan.FromMinutes(20)) fail = null;
        if (fail != null && DateTime.Now - fail.LastAt < LoginDelay(fail.Count))
        {
            var wait = (int)Math.Ceiling((LoginDelay(fail.Count) - (DateTime.Now - fail.LastAt)).TotalSeconds);
            return PanelUserRules.Fail<LoginResponse>(EResponseStatusCode.TooManyRequests,
                $"تلاش ناموفق زیاد بود؛ {wait} ثانیهٔ دیگر دوباره امتحان کنید.");
        }

        // ۱. بررسی کپچا — یک‌بارمصرف، حتی اگر جواب غلط باشد (پنتست WSTG-AUTH-02)
        var captchaKey = string.Format(CacheKey.AdminCaptcha, query.CaptchaToken);
        var storedCaptcha = _redisCacheManager.Read(captchaKey);
        _redisCacheManager.Remove(captchaKey);
        if (!string.IsNullOrEmpty(_captchaDevBypass) && query.CaptchaValue == _captchaDevBypass)
            storedCaptcha = _captchaDevBypass;

        if (string.IsNullOrEmpty(storedCaptcha))
            return PanelUserRules.Fail<LoginResponse>(EResponseStatusCode.WrongParameters,
                "کد امنیتی منقضی شده است؛ کد جدید را وارد کنید.");

        if (!string.Equals(storedCaptcha, query.CaptchaValue, StringComparison.OrdinalIgnoreCase))
            return PanelUserRules.Fail<LoginResponse>(EResponseStatusCode.WrongParameters,
                "کد امنیتی اشتباه است.");

        // ۲. خواندن کاربر با EF (بدون SP)
        var user = await _userRepository.CheckPanelUserByUserNameAsync(query.Username, cancellationToken);

        if (user == null || !OmidBank.Common.Helper.Hashing.Cryptography.Verify(query.Password, user.Password))
        {
            var now = DateTime.Now;
            _redisCacheManager.Write(failKey, new LoginFail((fail?.Count ?? 0) + 1, fail?.FirstAt ?? now, now), ECacheTime.HalfAnHour);
            return MessageResponse.GenerateMessageResponse<LoginResponse>(EResponseStatusCode.InvalidPassword);
        }
        _redisCacheManager.Remove(failKey);

        // ۳. ورود دومرحله‌ای (پنتست WSTG-AUTH-06): اگر TOTP فعال است توکن نمی‌دهیم؛ فقط بلیت ۳ دقیقه‌ای برای Authentication/LoginTotp
        var panelUser = await _panelRepository.GetPanelUserAsync(user.Id, cancellationToken);
        if (panelUser?.TotpEnabled == true)
        {
            var ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var expiresAt = DateTime.Now.AddMinutes(3);
            _redisCacheManager.Write(string.Format(PanelTotp.PendingKey, ticket),
                new TotpPending(user.Id, user.UserName, expiresAt), ECacheTime.ThreeMinutes);

            return MessageResponse.GenerateMessageResponse<LoginResponse>(EResponseStatusCode.DoneSuccessfully, new LoginResponse
            {
                TotpRequired = true,
                OtpTracker = ticket,
                OtpExpireTime = expiresAt
            });
        }

        return await IssueTokenAsync(user, query.RequestInfo, cancellationToken);
    }

    /// <summary>مرحلهٔ دوم ورود: بلیت مرحلهٔ اول + کد ۶ رقمی اپ Authenticator ← توکن (پنتست WSTG-AUTH-06).</summary>
    public async Task<BaseMessageResponse<LoginResponse>> Handle(LoginTotpQuery query, CancellationToken cancellationToken)
    {
        const string expired = "مهلت ورود تمام شده است؛ دوباره نام کاربری و رمز را وارد کنید.";
        var pendingKey = string.Format(PanelTotp.PendingKey, query.OtpTracker?.Trim());
        var pending = _redisCacheManager.Read<TotpPending>(pendingKey);
        if (pending == null || pending.ExpiresAt < DateTime.Now)
            return PanelUserRules.Fail<LoginResponse>(EResponseStatusCode.WrongParameters, expired);

        var panelUser = await _panelRepository.GetPanelUserAsync(pending.PanelUserId, cancellationToken);
        var key = PanelTotp.Key(_configuration);
        if (panelUser is not { IsActive: true, TotpEnabled: true } || string.IsNullOrEmpty(panelUser.TotpSecret) || key == null)
        {
            _redisCacheManager.Remove(pendingKey);
            return PanelUserRules.Fail<LoginResponse>(EResponseStatusCode.WrongParameters, expired);
        }

        var error = PanelTotp.Check(_redisCacheManager, panelUser.Id, PanelTotp.Decrypt(key, panelUser.TotpSecret), query.Code);
        if (error != null)
        {
            if (error.Value.Code == EResponseStatusCode.TooManyRequests) _redisCacheManager.Remove(pendingKey);
            return PanelUserRules.Fail<LoginResponse>(error.Value.Code, error.Value.Message);
        }
        _redisCacheManager.Remove(pendingKey); // بلیت یک‌بارمصرف

        var user = await _userRepository.CheckPanelUserByUserNameAsync(pending.UserName, cancellationToken);
        if (user == null)
            return PanelUserRules.Fail<LoginResponse>(EResponseStatusCode.WrongParameters, expired);

        return await IssueTokenAsync(user, query.RequestInfo, cancellationToken);
    }

    private async Task<BaseMessageResponse<LoginResponse>> IssueTokenAsync(UserModel user, RequestInfo requestInfo, CancellationToken cancellationToken)
    {
        var roleMenuClaimPayload = user.RoleMenuModels
            .Where(o => !string.IsNullOrEmpty(o.MenuUrl))
            .Select(o => new { MenuUrl = o.MenuUrl })
            .Distinct()
            .ToList();

        var generateToken = _jwtService.GenerateAsync(
            user.Id,
            user.UserName,
            JsonSerializer.Serialize(user.RoleMenuModels.Select(o => o.RoleId).Distinct(), JsonHelper.JsonCamelCaseOption()),
            JsonSerializer.Serialize(user.RoleMenuModels.Select(o => o.RoleTitle).Distinct(), JsonHelper.JsonCamelCaseOption()),
            JsonSerializer.Serialize(roleMenuClaimPayload, JsonHelper.JsonCamelCaseOption()));

        var activeToken = ActiveTokenModel.CreateToken(
           token: generateToken,
           mobileNumber: user.MobileNumber,
           deviceInfo: requestInfo.DeviceInfo,
           version: requestInfo.Version,
           ip: _httpContextAccessor.HttpContext.Connection.RemoteIpAddress?.ToString(),
                timeStamp: DateTimeOffset.Now.AddDays(1).ToUnixTimeMilliseconds()
            );

        await activeTokenRepository.InsertTokenAsync(activeToken, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        SetTokenCookie(generateToken, user.Id);

        var response = MessageResponse.GenerateMessageResponse<LoginResponse>(EResponseStatusCode.DoneSuccessfully, new LoginResponse
        {
            Token = generateToken
        });

        return response;
    }

    public void SetTokenCookie(string token, int panelUserId)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Expires = DateTime.Now.AddDays(1),
            Path = "/",
            // پنتست WSTG-SESS-04. فرانت توکن را با هدر Bearer می‌فرستد (credentials: 'omit')، پس Strict چیزی را خراب نمی‌کند.
            Secure = true,
            SameSite = SameSiteMode.Strict
        };

        _httpContextAccessor.HttpContext.Response.Cookies.Append(CookieKey.Token, token, cookieOptions);
        _redisCacheManager.Write(string.Format(CacheKey.TosanUserSessionId, token), token, Enums.ECacheTime.OneDay);

        // لیست توکن‌های هر کاربر پنل، تا بعد از تغییر/ریست رمز همه باطل شوند (پیدا کردن با موبایل برای کاربر بی‌موبایل کار نمی‌کند)
        var sessionsKey = $"Admin:PanelSessions:{panelUserId}";
        var tokens = _redisCacheManager.Read<List<string>>(sessionsKey) ?? [];
        tokens.Add(token);
        _redisCacheManager.Write(sessionsKey, tokens, Enums.ECacheTime.OneDay);
    }

    /// <summary>تأخیر بعد از تلاش ناموفق (پنتست WSTG-AUTH-01): ۰–۵ بدون تأخیر، ۵–۱۰: ۱۰ث، ۱۰–۱۵: ۶۰ث، ۱۵–۲۰: ۱۲۰ث، بیشتر: ۳۰۰ث.</summary>
    private static TimeSpan LoginDelay(int failed) => failed switch
    {
        < 5 => TimeSpan.Zero,
        < 10 => TimeSpan.FromSeconds(10),
        < 15 => TimeSpan.FromSeconds(60),
        < 20 => TimeSpan.FromSeconds(120),
        _ => TimeSpan.FromSeconds(300)
    };
}

public sealed record LoginFail(int Count, DateTime FirstAt, DateTime LastAt);

public sealed record LoginQuery([Required] string Username, [Required] string Password, [Required] Guid CaptchaToken, [Required] string CaptchaValue) : BaseQuery<BaseMessageResponse<LoginResponse>>;

public sealed record LoginTotpQuery([Required] string OtpTracker, [Required] string Code) : BaseQuery<BaseMessageResponse<LoginResponse>>;

public sealed class LoginResponse
{
    public string? Token { get; set; }

    /// <summary>true یعنی رمز درست بود ولی کد TOTP لازم است: OtpTracker و کد را به Authentication/LoginTotp بفرستید.</summary>
    public bool TotpRequired { get; set; }
    public string OtpTracker { get; set; }
    public DateTime? OtpExpireTime { get; set; }
}
