using System.Text.Json.Serialization;
using IdentityService.Application.Handler.Admin.UserManagementPanel;
using IdentityService.Domain.Services.UserManagementPanel;
using Microsoft.Extensions.Configuration;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Cache;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Handler.Admin;

/// <summary>
/// ورود دومرحله‌ای پنل با TOTP (پنتست WSTG-AUTH-06). Login مثل قبل توکن می‌دهد؛ TOTP یک دروازهٔ بعد از آن است:
///   ۱. LoginHandler بعد از ساخت توکن MarkPendingAsync را صدا می‌زند: اگر TOTP کاربر فعال است، نشست «در انتظار کد» می‌شود
///   ۲. تا وقتی در انتظار است PanelAccessProvider هیچ کلیدی نمی‌دهد و MainMenu خالی است (Panel/Me و Logout کار می‌کنند)
///   ۳. Authentication/LoginTotp با همان توکن + کد ۶ رقمی ← نشست آزاد می‌شود
/// </summary>
public sealed class TotpLoginHandler : IBaseHandler<LoginTotpQuery, BaseMessageResponse<TotpLoginResponse>>
{
    private readonly IPanelAccessControlRepository _panelRepository;
    private readonly IRedisCacheManager _cache;
    private readonly IConfiguration _configuration;

    public TotpLoginHandler(IPanelAccessControlRepository panelRepository, IRedisCacheManager cache, IConfiguration configuration)
    {
        _panelRepository = panelRepository;
        _cache = cache;
        _configuration = configuration;
    }

    /// <summary>بعد از ساخت توکن در LoginHandler: TOTP فعال ← این توکن تا تأیید کد هیچ دسترسی‌ای ندارد.</summary>
    public static async Task MarkPendingAsync(IPanelAccessControlRepository panelRepository, IRedisCacheManager cache,
        int panelUserId, string token, CancellationToken cancellationToken)
    {
        var panelUser = await panelRepository.GetPanelUserAsync(panelUserId, cancellationToken);
        if (panelUser?.TotpEnabled == true)
            cache.Write(string.Format(PanelTotp.PendingKey, token), new TotpPending(panelUserId, DateTime.Now), ECacheTime.OneDay);
    }

    /// <summary>این نشست هنوز کد TOTP را نزده است؟ (PanelAccessProvider، MainMenu و Panel/Me)</summary>
    public static bool IsPending(IRedisCacheManager cache, string? token) =>
        !string.IsNullOrWhiteSpace(token) && cache.Read<TotpPending>(string.Format(PanelTotp.PendingKey, token)) != null;

    /// <summary>کد اپ Authenticator برای نشست جاری ← نشست آزاد می‌شود.</summary>
    public async Task<BaseMessageResponse<TotpLoginResponse>> Handle(LoginTotpQuery query, CancellationToken cancellationToken)
    {
        var pendingKey = string.Format(PanelTotp.PendingKey, query.Token);
        var pending = _cache.Read<TotpPending>(pendingKey);
        if (pending == null || pending.PanelUserId != query.PanelUserId)
            return PanelUserRules.Fail<TotpLoginResponse>(EResponseStatusCode.InvalidOperation, "این نشست به کد تأیید نیاز ندارد.");

        var panelUser = await _panelRepository.GetPanelUserAsync(pending.PanelUserId, cancellationToken);
        var key = PanelTotp.Key(_configuration);
        if (panelUser is not { IsActive: true, TotpEnabled: true } || string.IsNullOrEmpty(panelUser.TotpSecret) || key == null)
            return PanelUserRules.Fail<TotpLoginResponse>(EResponseStatusCode.InvalidOperation, "ورود دومرحله‌ای در دسترس نیست؛ دوباره وارد شوید.");

        var error = PanelTotp.Check(_cache, panelUser.Id, PanelTotp.Decrypt(key, panelUser.TotpSecret), query.Code);
        if (error != null)
            return PanelUserRules.Fail<TotpLoginResponse>(error.Value.Code, error.Value.Message);

        _cache.Remove(pendingKey);
        return MessageResponse.GenerateMessageResponse(EResponseStatusCode.DoneSuccessfully, new TotpLoginResponse { Token = query.Token });
    }
}

/// <summary>Token و PanelUserId را کنترلر از نشست جاری پر می‌کند، نه از بدنهٔ درخواست.</summary>
public sealed record LoginTotpQuery([Required] string Code) : BaseQuery<BaseMessageResponse<TotpLoginResponse>>
{
    [JsonIgnore] public string Token { get; init; } = "";
    [JsonIgnore] public int PanelUserId { get; init; }
}

/// <summary>خروجی Authentication/LoginTotp؛ همان فیلدهای LoginResponse (Token همان توکن Login است).</summary>
public class TotpLoginResponse : LoginResponse
{
}
