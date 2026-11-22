using System.Text.Json.Serialization;
using IdentityService.Application.Handler.Admin.UserManagementPanel;
using IdentityService.Domain.Services.UserManagementPanel;
using Microsoft.Extensions.Configuration;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Cache;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Handler.Admin;

// پنتست WSTG-AUTH-06: فعال‌سازی ورود دومرحله‌ای TOTP توسط خود کاربر پنل.
//   ۱. Authentication/Totp/Setup  ← راز جدید + otpauth (فرانت QR می‌سازد)؛ هنوز فعال نیست
//   ۲. Authentication/Totp/Enable ← اولین کد اپ؛ درست بود TotpEnabled = true
//   ۳. Authentication/Totp/Disable ← با یک کد درست خاموش می‌شود
// ادمین برای گوشی گم‌شده: UserManagement/PanelUsers/{id}/ResetTotp

public sealed record TotpSetupResponse(string Secret, string OtpAuthUri);

public sealed record TotpSetupCommand([property: JsonIgnore] int PanelUserId = 0) : BaseCommand<BaseMessageResponse<TotpSetupResponse>>;

public sealed record TotpEnableCommand(string Code, [property: JsonIgnore] int PanelUserId = 0) : BaseCommand<BaseMessageResponse<bool>>;

public sealed record TotpDisableCommand(string Code, [property: JsonIgnore] int PanelUserId = 0) : BaseCommand<BaseMessageResponse<bool>>;

public sealed record ResetPanelUserTotpCommand(int Id) : BaseCommand<BaseMessageResponse<bool>>;

public sealed class PanelTotpHandlers :
    IBaseHandler<TotpSetupCommand, BaseMessageResponse<TotpSetupResponse>>,
    IBaseHandler<TotpEnableCommand, BaseMessageResponse<bool>>,
    IBaseHandler<TotpDisableCommand, BaseMessageResponse<bool>>,
    IBaseHandler<ResetPanelUserTotpCommand, BaseMessageResponse<bool>>
{
    private const string NotConfigured = "ورود دومرحله‌ای روی سرور تنظیم نشده است (Totp:EncryptionKey).";

    private readonly IPanelAccessControlRepository _repository;
    private readonly IRedisCacheManager _cache;
    private readonly IConfiguration _configuration;

    public PanelTotpHandlers(IPanelAccessControlRepository repository, IRedisCacheManager cache, IConfiguration configuration)
    {
        _repository = repository;
        _cache = cache;
        _configuration = configuration;
    }

    public async Task<BaseMessageResponse<TotpSetupResponse>> Handle(TotpSetupCommand command, CancellationToken cancellationToken)
    {
        var key = PanelTotp.Key(_configuration);
        if (key == null)
            return PanelUserRules.Fail<TotpSetupResponse>(EResponseStatusCode.InvalidOperation, NotConfigured);

        var user = await _repository.GetPanelUserAsync(command.PanelUserId, cancellationToken);
        if (user == null)
            return MessageResponse.GenerateMessageResponse<TotpSetupResponse>(EResponseStatusCode.NotFound);
        // اگر فعال است راز جدید نمی‌دهیم؛ وگرنه کسی که فقط نشست را دزدیده راز را عوض می‌کند
        if (user.TotpEnabled)
            return PanelUserRules.Fail<TotpSetupResponse>(EResponseStatusCode.InvalidOperation,
                "ورود دومرحله‌ای فعال است؛ برای ثبت دوباره اول آن را غیرفعال کنید.");

        var secret = PanelTotp.NewSecret();
        await _repository.SetPanelUserTotpAsync(user.Id, PanelTotp.Encrypt(key, secret), false, cancellationToken);

        var issuer = _configuration["Totp:Issuer"] ?? "AdminPanel";
        return MessageResponse.GenerateMessageResponse(EResponseStatusCode.DoneSuccessfully,
            new TotpSetupResponse(secret, PanelTotp.OtpAuthUri(issuer, user.UserName, secret)));
    }

    public async Task<BaseMessageResponse<bool>> Handle(TotpEnableCommand command, CancellationToken cancellationToken)
    {
        var (user, secret, error) = await LoadAsync(command.PanelUserId, cancellationToken);
        if (error != null) return error;
        if (user!.TotpEnabled)
            return Done();

        var check = PanelTotp.Check(_cache, user.Id, secret!, command.Code);
        if (check != null)
            return PanelUserRules.Fail<bool>(check.Value.Code, check.Value.Message);

        await _repository.SetPanelUserTotpAsync(user.Id, user.TotpSecret, true, cancellationToken);
        return Done();
    }

    public async Task<BaseMessageResponse<bool>> Handle(TotpDisableCommand command, CancellationToken cancellationToken)
    {
        var (user, secret, error) = await LoadAsync(command.PanelUserId, cancellationToken);
        if (error != null) return error;
        if (!user!.TotpEnabled)
            return PanelUserRules.Fail<bool>(EResponseStatusCode.InvalidOperation, "ورود دومرحله‌ای فعال نیست.");

        var check = PanelTotp.Check(_cache, user.Id, secret!, command.Code);
        if (check != null)
            return PanelUserRules.Fail<bool>(check.Value.Code, check.Value.Message);

        await _repository.SetPanelUserTotpAsync(user.Id, null, false, cancellationToken);
        return Done();
    }

    public async Task<BaseMessageResponse<bool>> Handle(ResetPanelUserTotpCommand command, CancellationToken cancellationToken)
    {
        if (!await _repository.SetPanelUserTotpAsync(command.Id, null, false, cancellationToken))
            return MessageResponse.GenerateMessageResponse<bool>(EResponseStatusCode.NotFound);
        _cache.Remove(string.Format(PanelTotp.FailKey, command.Id));
        return Done();
    }

    private async Task<(Domain.Entity.PanelUserEntity? User, string? Secret, BaseMessageResponse<bool>? Error)> LoadAsync(
        int panelUserId, CancellationToken cancellationToken)
    {
        var key = PanelTotp.Key(_configuration);
        if (key == null)
            return (null, null, PanelUserRules.Fail<bool>(EResponseStatusCode.InvalidOperation, NotConfigured));

        var user = await _repository.GetPanelUserAsync(panelUserId, cancellationToken);
        if (user == null)
            return (null, null, MessageResponse.GenerateMessageResponse<bool>(EResponseStatusCode.NotFound));
        if (string.IsNullOrEmpty(user.TotpSecret))
            return (null, null, PanelUserRules.Fail<bool>(EResponseStatusCode.InvalidOperation, "اول Totp/Setup را بزنید."));

        return (user, PanelTotp.Decrypt(key, user.TotpSecret), null);
    }

    private static BaseMessageResponse<bool> Done() =>
        MessageResponse.GenerateMessageResponse(EResponseStatusCode.DoneSuccessfully, true);
}
