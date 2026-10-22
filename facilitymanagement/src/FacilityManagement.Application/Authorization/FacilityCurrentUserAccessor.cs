using Microsoft.AspNetCore.Http;

namespace FacilityManagement.Application.Authorization;

/// <summary>
/// کاربر جاری Handlerها: همان PanelAccess که [RequirePermission] (FacilityManagement.Common.Authorization) در HttpContext گذاشته،
/// به FacilityPanelUser تبدیل می‌شود (یک بار در هر درخواست).
/// </summary>
public sealed class FacilityCurrentUserAccessor : IFacilityCurrentUser
{
    private const string ItemKey = "__FacilityPanelUser";

    private readonly IHttpContextAccessor _accessor;

    public FacilityCurrentUserAccessor(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public FacilityPanelUser Value
    {
        get
        {
            var http = _accessor.HttpContext ?? throw new InvalidOperationException("درخواست HTTP جاری وجود ندارد.");
            if (http.Items[ItemKey] is FacilityPanelUser user) return user;
            var access = http.GetPanelAccess() ?? throw new InvalidOperationException("Endpoint باید [RequirePermission] داشته باشد.");
            user = FacilityPanelUser.From(access);
            http.Items[ItemKey] = user;
            return user;
        }
    }
}
