using System.Security.Cryptography;
using IdentityService.Application.Handler.Admin.UserManagementPanel;
using IdentityService.Domain.IRepositories;
using IdentityService.Domain.Services.UserManagementPanel;
using Microsoft.Extensions.Configuration;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Cache;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Handler.Admin;

/// <summary>
/// ورود دومرحله‌ای پنل با TOTP (پنتست WSTG-AUTH-06)، جدا از LoginHandler:
///   مرحلهٔ ۱ (داخل LoginHandler): رمز درست + TOTP فعال ← StartAsync بلیت ۳ دقیقه‌ای می‌دهد، بدون توکن
///   مرحلهٔ ۲ (Authentication/LoginTotp): بلیت + کد ۶ رقمی ← LoginHandler.IssueTokenAsync توکن می‌دهد
/// </summary>
public sealed class TotpLoginHandler : IBaseHandler<LoginTotpQuery, BaseMessageResponse<TotpLoginResponse>>
{
    private const string Expired = "مهلت ورود تمام شده است؛ دوباره نام کاربری و رمز را وارد کنید.";

    private readonly LoginHandler _loginHandler;
    private readonly IUserRepository _userRepository;
    private readonly IPanelAccessControlRepository _panelRepository;
    private readonly IRedisCacheManager _cache;
    private readonly IConfiguration _configuration;

    public TotpLoginHandler(LoginHandler loginHandler, IUserRepository userRepository,
        IPanelAccessControlRepository panelRepository, IRedisCacheManager cache, IConfiguration configuration)
    {
        _loginHandler = loginHandler;
        _userRepository = userRepository;
        _panelRepository = panelRepository;
        _cache = cache;
        _configuration = configuration;
    }

    /// <summary>
    /// بعد از رمز درست در LoginHandler صدا زده می‌شود.
    /// TOTP خاموش ← null (LoginHandler مثل قبل توکن می‌دهد)؛ روشن ← پاسخ بدون Token و با OtpTracker (بلیت یک‌بارمصرف).
    /// LoginResponse دست نمی‌خورد: فرانت از «Token خالی + OtpTracker پر» می‌فهمد که کد TOTP لازم است.
    /// </summary>
    public static async Task<BaseMessageResponse<LoginResponse>?> StartAsync(IPanelAccessControlRepository panelRepository,
        IRedisCacheManager cache, int panelUserId, string userName, CancellationToken cancellationToken)
    {
        var panelUser = await panelRepository.GetPanelUserAsync(panelUserId, cancellationToken);
        if (panelUser?.TotpEnabled != true)
            return null;

        var ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expiresAt = DateTime.Now.AddMinutes(3);
        cache.Write(string.Format(PanelTotp.PendingKey, ticket), new TotpPending(panelUserId, userName, expiresAt), ECacheTime.ThreeMinutes);

        return MessageResponse.GenerateMessageResponse(EResponseStatusCode.DoneSuccessfully, new LoginResponse
        {
            OtpTracker = ticket,
            OtpExpireTime = expiresAt
        });
    }

    /// <summary>مرحلهٔ دوم: بلیت مرحلهٔ اول + کد اپ Authenticator ← توکن.</summary>
    public async Task<BaseMessageResponse<TotpLoginResponse>> Handle(LoginTotpQuery query, CancellationToken cancellationToken)
    {
        var pendingKey = string.Format(PanelTotp.PendingKey, query.OtpTracker?.Trim());
        var pending = _cache.Read<TotpPending>(pendingKey);
        if (pending == null || pending.ExpiresAt < DateTime.Now)
            return PanelUserRules.Fail<TotpLoginResponse>(EResponseStatusCode.WrongParameters, Expired);

        var panelUser = await _panelRepository.GetPanelUserAsync(pending.PanelUserId, cancellationToken);
        var key = PanelTotp.Key(_configuration);
        if (panelUser is not { IsActive: true, TotpEnabled: true } || string.IsNullOrEmpty(panelUser.TotpSecret) || key == null)
        {
            _cache.Remove(pendingKey);
            return PanelUserRules.Fail<TotpLoginResponse>(EResponseStatusCode.WrongParameters, Expired);
        }

        var error = PanelTotp.Check(_cache, panelUser.Id, PanelTotp.Decrypt(key, panelUser.TotpSecret), query.Code);
        if (error != null)
        {
            if (error.Value.Code == EResponseStatusCode.TooManyRequests) _cache.Remove(pendingKey); // قفل شد ← از اول
            return PanelUserRules.Fail<TotpLoginResponse>(error.Value.Code, error.Value.Message);
        }
        _cache.Remove(pendingKey); // بلیت یک‌بارمصرف

        var user = await _userRepository.CheckPanelUserByUserNameAsync(pending.UserName, cancellationToken);
        if (user == null)
            return PanelUserRules.Fail<TotpLoginResponse>(EResponseStatusCode.WrongParameters, Expired);

        return await _loginHandler.IssueTokenAsync<TotpLoginResponse>(user, query.RequestInfo, cancellationToken);
    }
}

public sealed record LoginTotpQuery([Required] string OtpTracker, [Required] string Code) : BaseQuery<BaseMessageResponse<TotpLoginResponse>>;

/// <summary>خروجی Authentication/LoginTotp؛ همان فیلدهای LoginResponse (Token و ...).</summary>
public class TotpLoginResponse : LoginResponse
{
}
