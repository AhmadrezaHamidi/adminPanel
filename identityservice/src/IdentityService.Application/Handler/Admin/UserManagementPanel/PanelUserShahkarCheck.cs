using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using OmidBank.Common.Cache;
using OmidBank.Common.InternalThirdParty.ShahkarService;
using OmidBank.Common.InternalThirdParty.ShahkarService.Request;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel;

/// <summary>
/// تطبیق کد ملی و موبایل کاربر پنل با شاهکار؛ عیناً همان فراخوانی RegisterService.CheckShahkar
/// (ShahkarServiceProvider از OmidBank.Common با تنظیمات ShahkarProviders).
/// خروجی null یعنی تطبیق دارد؛ وگرنه پاسخ خطا.
/// </summary>
public sealed class PanelUserShahkarCheck(
    IConfiguration configuration,
    IRedisCacheManager redisCacheManager,
    IOptions<ShahkarServiceProvider.ShahkarProviderOptions> shahkarOptions,
    HttpClient httpClient)
{
    public async Task<BaseMessageResponse<T>?> CheckAsync<T>(string mobileNumber, string nationalCode, CancellationToken cancellationToken)
    {
        var shahkarServiceProvider = new ShahkarServiceProvider(configuration, redisCacheManager, shahkarOptions, httpClient);
        var checkIsMatched = await shahkarServiceProvider.ValidateIdentityByShahkar(new ShahkarRequestViewModel()
        {
            MobileNumber = mobileNumber,
            NationalId = nationalCode,
        }, cancellationToken);

        if (checkIsMatched is null)
            return PanelUserRules.Fail<T>(EResponseStatusCode.ShahkarServiceIsNotAvailable, "سرویس شاهکار در دسترس نیست؛ کمی بعد دوباره تلاش کنید.");
        if (checkIsMatched.Data.response != 200)
            return PanelUserRules.Fail<T>(EResponseStatusCode.ShahkarError, "شمارهٔ موبایل به نام این کد ملی نیست (استعلام شاهکار).");
        return null;
    }
}
