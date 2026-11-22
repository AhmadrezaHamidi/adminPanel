using System.Text.Json.Serialization;
using IdentityService.Application.Handler.Admin.UserManagementPanel;
using IdentityService.Contracts.Admin.Repositories.ActiveTokens;
using IdentityService.Domain.Models;
using IdentityService.Domain.Services.UserManagementPanel;
using IdentityService.Services.IServices;
using IdentityService.Services.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Cache;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Handler.Admin;

/// <summary>
/// مرحلهٔ دوم ورود پنل با کد پیامکی (پنتست WSTG-AUTH-06)، به همان روش OTP ِ v3 ِ Identity
/// (ActivationCode در Mongo + ISmsService.SendActivationCodeFromThirdPartyOmidTech). Login مثل قبل توکن می‌دهد:
///   ۱. LoginHandler بعد از ساخت توکن MarkPending را صدا می‌زند ← نشست «در انتظار کد»
///   ۲. تا وقتی در انتظار است PanelAccessProvider هیچ کلیدی نمی‌دهد و MainMenu 403 است (Panel/Me و Logout کار می‌کنند)
///   ۳. Authentication/LoginTotp/Send ← پیامک به موبایل خود کاربر (از دیتابیس، نه از هدر)
///   ۴. Authentication/LoginTotp با همان توکن + کد ← نشست آزاد می‌شود
/// محدودیت‌ها: هر ارسال حداقل ۶۰ ثانیه فاصله و حداکثر ۵ ارسال در ۳۰ دقیقه؛ ۵ کد اشتباه ← کد باطل، باید دوباره ارسال شود؛ کد ۳ دقیقه اعتبار دارد.
/// </summary>
public sealed class TotpLoginHandler :
    IBaseHandler<LoginTotpQuery, BaseMessageResponse<TotpLoginResponse>>,
    IBaseHandler<SendLoginTotpCommand, BaseMessageResponse<TotpLoginResponse>>
{
    private const string PendingKey = "Admin:LoginOtpPending:{0}"; // توکن
    private const string SendKey = "Admin:LoginOtpSend:{0}";       // کاربر
    private const string FailKey = "Admin:LoginOtpFail:{0}";       // کاربر
    private const int MaxFails = 5, MaxSends = 5;

    private readonly IPanelAccessQueryRepository _panelRepository;
    private readonly IActiveTokenCommandRepository _activeTokenCommandRepository;
    private readonly IActiveTokenQueryRepository _activeTokenQueryRepository;
    private readonly ISmsService _smsService;
    private readonly IRedisCacheManager _cache;
    private readonly IConfiguration _configuration;
    private readonly bool _isSmsTest;

    public TotpLoginHandler(IPanelAccessQueryRepository panelRepository, IActiveTokenCommandRepository activeTokenCommandRepository,
        IActiveTokenQueryRepository activeTokenQueryRepository, ISmsService smsService, IRedisCacheManager cache,
        IConfiguration configuration, IWebHostEnvironment env)
    {
        _panelRepository = panelRepository;
        _activeTokenCommandRepository = activeTokenCommandRepository;
        _activeTokenQueryRepository = activeTokenQueryRepository;
        _smsService = smsService;
        _cache = cache;
        _configuration = configuration;
        // فقط Development با IsSmsTest = True: کد ثابت 123456 (همان GenerateCode(true) ِ v3) برای تست خودکار
        _isSmsTest = env.IsDevelopment() && string.Equals(configuration["IsSmsTest"], "True", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>بعد از ساخت توکن در LoginHandler: این توکن تا تأیید کد پیامکی هیچ دسترسی‌ای ندارد.</summary>
    public static void MarkPending(IRedisCacheManager cache, int panelUserId, string token) =>
        cache.Write(string.Format(PendingKey, token), new LoginOtpPending(panelUserId, DateTime.Now), ECacheTime.OneDay);

    /// <summary>این نشست هنوز کد پیامکی را نزده است؟ (PanelAccessProvider، MainMenu و Panel/Me)</summary>
    public static bool IsPending(IRedisCacheManager cache, string? token) =>
        !string.IsNullOrWhiteSpace(token) && cache.Read<LoginOtpPending>(string.Format(PendingKey, token)) != null;

    /// <summary>ارسال (یا ارسال دوباره) کد به موبایل خود کاربر.</summary>
    public async Task<BaseMessageResponse<TotpLoginResponse>> Handle(SendLoginTotpCommand command, CancellationToken cancellationToken)
    {
        var (mobile, error) = await PendingMobileAsync(command.Token, command.PanelUserId, cancellationToken);
        if (error != null) return error;

        var sendKey = string.Format(SendKey, command.PanelUserId);
        var send = _cache.Read<LoginOtpSend>(sendKey);
        if (send != null && DateTime.Now - send.FirstAt > TimeSpan.FromMinutes(30)) send = null;
        if (send != null && DateTime.Now - send.LastAt < TimeSpan.FromSeconds(60))
            return PanelUserRules.Fail<TotpLoginResponse>(EResponseStatusCode.TooManyRequests,
                $"کد قبلی تازه ارسال شده؛ {60 - (int)(DateTime.Now - send.LastAt).TotalSeconds} ثانیهٔ دیگر دوباره امتحان کنید.");
        if (send != null && send.Count >= MaxSends)
            return PanelUserRules.Fail<TotpLoginResponse>(EResponseStatusCode.TooManyRequests, "تعداد ارسال کد زیاد بود؛ ۳۰ دقیقهٔ دیگر دوباره وارد شوید.");

        // همان روش LoginService ِ v3: کدهای قبلی باطل، کد جدید در ActivationCode، پیامک با OmidTech
        var activationCode = new ActivationCodeModel(mobile!) { Type = Enums.ActivationCode.Login };
        activationCode.GenerateCode(_isSmsTest);
        activationCode.SetTime(DateTime.Now);
        await _activeTokenCommandRepository.DeactivateActivationCodeByMobileNumber(mobile!, cancellationToken);
        await _activeTokenCommandRepository.InsertActivationCodeAsync(activationCode, cancellationToken);

        var sent = _isSmsTest || await _smsService.SendActivationCodeFromThirdPartyOmidTech(new SendActivitionCodeOmidTechViewModel
        {
            MobileNumber = mobile,
            Scheduler = null,
            Code = activationCode.Code,
            Url = _configuration["MessageServiceUrl"],
            ApiKeyInternal = _configuration["ApiKeyInternal"]
        }, cancellationToken);
        if (!sent)
            return MessageResponse.GenerateMessageResponse<TotpLoginResponse>(EResponseStatusCode.InternalServerError);

        var now = DateTime.Now;
        _cache.Write(sendKey, new LoginOtpSend((send?.Count ?? 0) + 1, send?.FirstAt ?? now, now), ECacheTime.HalfAnHour);
        _cache.Remove(string.Format(FailKey, command.PanelUserId)); // کد جدید ← شمارش اشتباه از صفر

        return MessageResponse.GenerateMessageResponse(EResponseStatusCode.DoneSuccessfully, new TotpLoginResponse
        {
            OtpExpireTime = now.AddMinutes(3) // همان ۳ دقیقهٔ VerifyActivationCodeAsync
        });
    }

    /// <summary>کد پیامکی برای نشست جاری ← نشست آزاد می‌شود.</summary>
    public async Task<BaseMessageResponse<TotpLoginResponse>> Handle(LoginTotpQuery query, CancellationToken cancellationToken)
    {
        var (mobile, error) = await PendingMobileAsync(query.Token, query.PanelUserId, cancellationToken);
        if (error != null) return error;

        var failKey = string.Format(FailKey, query.PanelUserId);
        var fails = _cache.Read<LoginOtpFail>(failKey)?.Count ?? 0;
        if (fails >= MaxFails)
            return PanelUserRules.Fail<TotpLoginResponse>(EResponseStatusCode.TooManyRequests, "کد اشتباه زیاد وارد شد؛ کد جدید بگیرید.");

        var code = query.Code?.Trim() ?? "";
        var activationCode = new ActivationCodeModel(mobile!, code);
        activationCode.SetTime(DateTime.Now);
        var valid = code.Length is >= 4 and <= 8 && code.All(char.IsAsciiDigit)
                    && await _activeTokenQueryRepository.VerifyActivationCodeAsync(activationCode, cancellationToken);
        if (!valid)
        {
            _cache.Write(failKey, new LoginOtpFail(fails + 1), ECacheTime.HalfAnHour);
            if (fails + 1 >= MaxFails) // v3 محدودیت نداشت: اینجا بعد از ۵ اشتباه کد باطل می‌شود
                await _activeTokenCommandRepository.DeactivateActivationCodeByMobileNumber(mobile!, cancellationToken);
            return PanelUserRules.Fail<TotpLoginResponse>(EResponseStatusCode.InvalidOtpCode, "کد تأیید اشتباه یا منقضی است.");
        }

        await _activeTokenCommandRepository.DeactivateActivationCodeAsync(activationCode, cancellationToken); // یک‌بارمصرف
        _cache.Remove(failKey);
        _cache.Remove(string.Format(PendingKey, query.Token));
        return MessageResponse.GenerateMessageResponse(EResponseStatusCode.DoneSuccessfully, new TotpLoginResponse { Token = query.Token });
    }

    /// <summary>نشست باید در انتظار کد و مال همین کاربر باشد؛ موبایل از رکورد کاربر (Person)، نه از هدر درخواست.</summary>
    private async Task<(string? Mobile, BaseMessageResponse<TotpLoginResponse>? Error)> PendingMobileAsync(
        string token, int panelUserId, CancellationToken cancellationToken)
    {
        var pending = _cache.Read<LoginOtpPending>(string.Format(PendingKey, token));
        if (pending == null || pending.PanelUserId != panelUserId)
            return (null, PanelUserRules.Fail<TotpLoginResponse>(EResponseStatusCode.InvalidOperation, "این نشست به کد تأیید نیاز ندارد."));

        var user = await _panelRepository.GetActivePanelUserAsync(panelUserId, cancellationToken);
        var mobile = user?.Person?.MobileNumber?.Trim();
        if (string.IsNullOrEmpty(mobile))
            return (null, PanelUserRules.Fail<TotpLoginResponse>(EResponseStatusCode.InvalidOperation,
                "برای این کاربر شماره موبایل ثبت نشده است؛ با مدیر سیستم تماس بگیرید."));
        return (mobile, null);
    }
}

/// <summary>Token و PanelUserId را کنترلر از نشست جاری پر می‌کند، نه از بدنهٔ درخواست.</summary>
public sealed record LoginTotpQuery([Required] string Code) : BaseQuery<BaseMessageResponse<TotpLoginResponse>>
{
    [JsonIgnore] public string Token { get; init; } = "";
    [JsonIgnore] public int PanelUserId { get; init; }
}

public sealed record SendLoginTotpCommand : BaseCommand<BaseMessageResponse<TotpLoginResponse>>
{
    [JsonIgnore] public string Token { get; init; } = "";
    [JsonIgnore] public int PanelUserId { get; init; }
}

/// <summary>خروجی LoginTotp و LoginTotp/Send؛ همان فیلدهای LoginResponse (Token، OtpExpireTime).</summary>
public class TotpLoginResponse : LoginResponse
{
}

public sealed record LoginOtpPending(int PanelUserId, DateTime CreatedAt);
public sealed record LoginOtpSend(int Count, DateTime FirstAt, DateTime LastAt);
public sealed record LoginOtpFail(int Count);
