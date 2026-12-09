namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;

/// <summary>
/// One shape for every login step. Password step: <see cref="OtpTracker"/>, and either the code was sent
/// (<see cref="OtpExpireTime"/>) or <see cref="MustChangePassword"/> asks for LoginChangePassword first.
/// Code step: the session starts; <see cref="SessionId"/> goes into the HttpOnly cookie only, never into the body.
/// </summary>
public sealed class LoginResponse
{
    public Guid? OtpTracker { get; set; }

    public DateTime? OtpExpireTime { get; set; }

    public bool MustChangePassword { get; set; }

    /// <summary>0912***4567, so the user knows where the code went.</summary>
    public string? MaskedMobile { get; set; }

    /// <summary>For the controller's session cookie only; never serialized to the client.</summary>
    [Newtonsoft.Json.JsonIgnore]
    [System.Text.Json.Serialization.JsonIgnore]
    public string? SessionId { get; set; }

    public DateTime? SessionExpiresAt { get; set; }

    /// <summary>On a refused step (user's SMS step locked, daily SMS limit): for the controller's Retry-After header only; never serialized.</summary>
    [Newtonsoft.Json.JsonIgnore]
    [System.Text.Json.Serialization.JsonIgnore]
    public int? RetryAfterSeconds { get; set; }
}
