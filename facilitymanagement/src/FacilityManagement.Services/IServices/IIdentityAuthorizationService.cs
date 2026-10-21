namespace FacilityManagement.Services.IServices;

/// <summary>
/// Facility ← Identity: تبدیل توکن کاربر پنل به کاربر و مجوزها (PanelAccess از FacilityManagement.Common.Authorization).
/// همین سرویس IPanelAccessProvider ِ Facility است، پس [RequirePermission] بانک روی کنترلرهای Facility هم کار می‌کند.
/// </summary>
public interface IIdentityAuthorizationService : IPanelAccessProvider
{
}
