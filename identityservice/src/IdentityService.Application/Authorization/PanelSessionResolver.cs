using OmidBank.Common.JwtHelper;

namespace IdentityService.Application.Authorization;

public enum PanelSessionFailure { None, MissingToken, InvalidToken, UserInactive, SessionRevoked }

public sealed record PanelSessionResolution(CurrentPanelUser? User, PanelSessionFailure Failure)
{
    public bool IsValid => User is not null;
}

/// <summary>
/// توکن کوکی ← کاربر جاری با مجوزهای مؤثر. مشترک بین [RequirePermission] در Admin.Api
/// و Internal/Authorization/Resolve برای Facility.
/// نشستی که در Redis نیست یا نسلش قدیمی است رد می‌شود (بسته، نه باز).
/// </summary>
public sealed class PanelSessionResolver(IJwtService jwtService, IPermissionProvider permissionProvider, IPanelSessionStore sessions)
{
    public async Task<PanelSessionResolution> ResolveAsync(string? token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(token))
            return new(null, PanelSessionFailure.MissingToken);

        var validation = jwtService.ValidateToken(token);
        if (!validation.Item1 || !int.TryParse(validation.Item3?.UserId?.ToString(), out var panelUserId))
            return new(null, PanelSessionFailure.InvalidToken);

        var session = sessions.Get(token);
        if (session is null || session.PanelUserId != panelUserId)
            return new(null, PanelSessionFailure.SessionRevoked);

        var current = await permissionProvider.GetAsync(panelUserId, cancellationToken);
        if (current is null)
            return new(null, PanelSessionFailure.UserInactive);

        return new(current, PanelSessionFailure.None);
    }
}
