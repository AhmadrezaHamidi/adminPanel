using OmidBank.Common.JwtHelper;

namespace IdentityService.Application.Authorization;

public enum PanelSessionFailure { None, MissingToken, InvalidToken, UserInactive, SessionRevoked }

public sealed record PanelSessionResolution(CurrentPanelUser? User, PanelSessionFailure Failure)
{
    public bool IsValid => User is not null;
}

/// <summary>
/// توکن ← کاربر جاری با مجوزهای لحظه‌ای. مشترک بین فیلتر [RequirePermission] در Admin.Api
/// و Endpoint داخلی Internal/Authorization/Resolve که Facility صدا می‌زند.
///   - توکن نامعتبر یا کاربر غیرفعال ← رد
///   - نشستی که نسخه‌اش از نسخهٔ فعلی کاربر قدیمی‌تر است ← رد (معیار پذیرش ۶)
///   - نشستی که با خروج باطل شده ← رد
///   - نشست ثبت‌نشده (توکن‌های قبل از استقرار) ← مجاز
/// </summary>
public sealed class PanelSessionResolver(IJwtService jwtService, IPermissionProvider permissionProvider, IPanelSessionStore sessions)
{
    public async Task<PanelSessionResolution> ResolveAsync(string? token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(token))
            return new(null, PanelSessionFailure.MissingToken);

        // ⚠ امضای ValidateToken از کد Facility برداشته شده: (bool isValid, _, claims با UserId)
        var validation = jwtService.ValidateToken(token);
        if (!validation.Item1 || !int.TryParse(validation.Item3?.UserId?.ToString(), out var panelUserId))
            return new(null, PanelSessionFailure.InvalidToken);

        var current = await permissionProvider.GetAsync(panelUserId, cancellationToken);
        if (current is null)
            return new(null, PanelSessionFailure.UserInactive);

        var session = sessions.Get(token);
        if (session is not null &&
            (session.Revoked || session.PanelUserId != panelUserId || session.PermissionVersion < current.Permissions.PermissionVersion))
            return new(null, PanelSessionFailure.SessionRevoked);

        return new(current, PanelSessionFailure.None);
    }
}
