namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Response;

/// <summary>
/// One shape for every login step. Password step: <see cref="OtpTracker"/>, and either the code was sent
/// (<see cref="OtpExpireTime"/>) or <see cref="MustChangePassword"/> asks for LoginChangePassword first.
/// Code step: <see cref="Token"/>.
/// </summary>
public sealed class LoginResponse
{
    public Guid? OtpTracker { get; set; }

    public DateTime? OtpExpireTime { get; set; }

    public bool MustChangePassword { get; set; }

    /// <summary>0912***4567, so the user knows where the code went.</summary>
    public string? MaskedMobile { get; set; }

    public string? Token { get; set; }

    public DateTime? TokenExpiresAt { get; set; }
}
