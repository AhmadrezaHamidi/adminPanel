namespace OmidBank.IdentityAdmin.Infrastructure.Services.Tokens.Options;

/// <summary>The "Jwt" section. <see cref="SigningKey"/> comes from a secret store, never from appsettings.json.</summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "OmidBank.IdentityAdmin";
    public string Audience { get; set; } = "OmidBank.Panel";

    /// <summary>HMAC-SHA256 key, at least 32 bytes.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public int ClockSkewSeconds { get; set; } = 30;
}
