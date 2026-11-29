using Amazon.Runtime.Internal.Transform;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.IRepositories;
using IdentityService.Domain.Models;
using IdentityService.Application.Handler.Admin.UserManagementPanel;
using IdentityService.Application.Services.SecurityEvents;
using IdentityService.Domain.Entity.UserManagement.SecurityEvents;
using IdentityService.Domain.Services.UserManagementPanel;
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

public sealed class LoginHandler : IBaseHandler<LoginQuery, BaseMessageResponse<LoginResponse>>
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
    private readonly ISecurityEventLogger _securityEvents;

    public LoginHandler(IConfiguration configuration, IUserRepository userRepository, IJwtService jwtService,
        IAdminHandlerUtility handlerUtility, IWebHostEnvironment env, IHttpContextAccessor httpContextAccessor,
        IRedisCacheManager redisCacheManager, IActiveTokenRepository activeTokenRepository, IUnitOfWork unitOfWork,
        IPanelAccessControlRepository panelRepository, ISecurityEventLogger securityEvents)
    {
        _userRepository = userRepository;
        _jwtService = jwtService;
        _handlerUtility = handlerUtility;
        _env = env;
        _httpContextAccessor = httpContextAccessor;
        _redisCacheManager = redisCacheManager;
        this.activeTokenRepository = activeTokenRepository;
        this.unitOfWork = unitOfWork;
        _panelRepository = panelRepository;
        _securityEvents = securityEvents;
        _captchaDevBypass = env.IsDevelopment() ? configuration["Captcha:DevBypass"] : null;
        _maxSessions = Math.Max(1, configuration.GetValue("Login:MaxSessions", 1));
    }

    /// <summary>پنتست WSTG-SESS-09: حداکثر نشست همزمان هر کاربر پنل (پیش‌فرض ۱). ورود جدید قدیمی‌ترین نشست‌ها را باطل می‌کند.</summary>
    private readonly int _maxSessions;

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
            await _securityEvents.LogAsync(PanelSecurityEventType.UserLocked, false, userName: query.Username,
                reason: $"ورود در حالت قفل؛ {fail.Count} تلاش ناموفق");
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
        {
            await _securityEvents.LogAsync(PanelSecurityEventType.LoginFailed, false, userName: query.Username, reason: "کد امنیتی منقضی");
            return PanelUserRules.Fail<LoginResponse>(EResponseStatusCode.WrongParameters,
                "کد امنیتی منقضی شده است؛ کد جدید را وارد کنید.");
        }

        if (!string.Equals(storedCaptcha, query.CaptchaValue, StringComparison.OrdinalIgnoreCase))
        {
            await _securityEvents.LogAsync(PanelSecurityEventType.LoginFailed, false, userName: query.Username, reason: "کد امنیتی اشتباه");
            return PanelUserRules.Fail<LoginResponse>(EResponseStatusCode.WrongParameters,
                "کد امنیتی اشتباه است.");
        }

        // ۲. خواندن کاربر با EF (بدون SP)
        var user = await _userRepository.CheckPanelUserByUserNameAsync(query.Username, cancellationToken);

        // اول Verify (حتی برای کاربر ناموجود، با هش ساختگی) تا از زمان پاسخ نشود فهمید نام کاربری وجود دارد یا نه
        if (!PanelUserRules.VerifyPassword(query.Password, user?.Password) || user == null)
        {
            var now = DateTime.Now;
            var failCount = (fail?.Count ?? 0) + 1;
            _redisCacheManager.Write(failKey, new LoginFail(failCount, fail?.FirstAt ?? now, now), ECacheTime.HalfAnHour);
            // پنتست CONF-12 / LOG-01: رمز واردشده هرگز لاگ نمی‌شود (LOG-04)
            await _securityEvents.LogAsync(PanelSecurityEventType.LoginFailed, false, user?.Id, query.Username,
                user == null ? "نام کاربری ناموجود" : "رمز اشتباه");
            if (LoginDelay(failCount) > LoginDelay(failCount - 1))
                await _securityEvents.LogAsync(PanelSecurityEventType.UserLocked, false, user?.Id, query.Username,
                    $"{failCount} تلاش ناموفق؛ قفل {LoginDelay(failCount).TotalSeconds:0} ثانیه");
            // QA: متن یکسان برای نام کاربری ناموجود و رمز اشتباه (بدون افشای وجود کاربر)
            return PanelUserRules.Fail<LoginResponse>(EResponseStatusCode.InvalidPassword, "نام کاربری یا رمز عبور اشتباه است");
        }
        _redisCacheManager.Remove(failKey);

        // پنتست CRYP-03: هش قدیمی همین حالا bcrypt می‌شود (MustChangePassword دست نمی‌خورد)
        if (!PanelUserRules.IsBcrypt(user.Password))
            await _panelRepository.SetPanelUserPasswordAsync(user.Id, PanelUserRules.HashPassword(query.Password), null, cancellationToken);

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
           deviceInfo: query.RequestInfo.DeviceInfo,
           version: query.RequestInfo.Version,
           ip: _httpContextAccessor.HttpContext.Connection.RemoteIpAddress?.ToString(),
                timeStamp: DateTimeOffset.Now.AddDays(1).ToUnixTimeMilliseconds()
            );

        await activeTokenRepository.InsertTokenAsync(activeToken, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await SetTokenCookieAsync(generateToken, user.Id, cancellationToken);
        await _securityEvents.LogAsync(PanelSecurityEventType.LoginSuccess, true, user.Id, user.UserName);

        var response = MessageResponse.GenerateMessageResponse<LoginResponse>(EResponseStatusCode.DoneSuccessfully, new LoginResponse
        {
            Token = generateToken
        });

        return response;
    }

    public async Task SetTokenCookieAsync(string token, int panelUserId, CancellationToken cancellationToken)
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
        // پنتست WSTG-SESS-07: هش User-Agent همین دستگاه؛ PanelAccessProvider توکن را از دستگاه دیگر رد می‌کند
        _redisCacheManager.Write(PanelSessionDevice.Key(token), PanelSessionDevice.Fingerprint(_httpContextAccessor.HttpContext), Enums.ECacheTime.OneDay);

        // لیست توکن‌های هر کاربر پنل، تا بعد از تغییر/ریست رمز همه باطل شوند (پیدا کردن با موبایل برای کاربر بی‌موبایل کار نمی‌کند)
        var sessionsKey = $"Admin:PanelSessions:{panelUserId}";
        var tokens = _redisCacheManager.Read<List<string>>(sessionsKey) ?? [];
        tokens.Add(token);

        // پنتست WSTG-SESS-09: ورود همزمان از چند دستگاه. فقط _maxSessions نشست آخر می‌ماند و بقیه باطل می‌شوند.
        while (tokens.Count > _maxSessions)
        {
            var old = tokens[0];
            tokens.RemoveAt(0);
            _redisCacheManager.Remove(string.Format(CacheKey.TosanUserSessionId, old));
            await activeTokenRepository.DeActiveTokenAsync(old, cancellationToken);
            await _securityEvents.LogAsync(PanelSecurityEventType.SessionRevoked, true, panelUserId,
                reason: "ورود از دستگاه دیگر؛ نشست قدیمی بسته شد (SESS-09)");
        }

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

public sealed class LoginResponse
{
    public string? Token { get; set; }
    public string OtpTracker { get; set; }
    public DateTime? OtpExpireTime { get; set; }
}
