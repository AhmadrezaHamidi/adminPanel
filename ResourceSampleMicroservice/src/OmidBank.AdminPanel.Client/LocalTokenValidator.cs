using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace OmidBank.AdminPanel.Client;

/// <summary>
/// مرحلهٔ اول، بدون شبکه: امضا، صادرکننده، مخاطب و زمان انقضا. توکن جعلی یا منقضی هرگز به Redis و AdminPanel نمی‌رسد،
/// پس کسی نمی‌تواند با توکن‌های ساختگی کش را پر کند یا AdminPanel را زیر بار ببرد.
/// </summary>
public sealed class LocalTokenValidator
{
    private readonly JsonWebTokenHandler _handler = new() { MapInboundClaims = false };
    private readonly TokenValidationParameters _parameters;

    public LocalTokenValidator(IOptions<AdminPanelAuthOptions> options, TimeProvider clock)
    {
        var o = options.Value;
        _parameters = new TokenValidationParameters
        {
            ValidIssuer = o.Issuer,
            ValidAudience = o.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.SigningKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(o.ClockSkewSeconds),
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            // ساعت قابل تعویض برای تست.
            LifetimeValidator = (notBefore, expires, _, p) =>
            {
                var now = clock.GetUtcNow().UtcDateTime;
                return expires is not null && now < expires.Value.Add(p.ClockSkew) &&
                       (notBefore is null || now >= notBefore.Value.Subtract(p.ClockSkew));
            }
        };
    }

    /// <returns><c>null</c> وقتی توکن معتبر نیست؛ وگرنه شناسه کاربر و زمان انقضا (UTC).</returns>
    public async Task<ValidToken?> ValidateAsync(string token)
    {
        if (token.Length > 4096)
            return null;

        var result = await _handler.ValidateTokenAsync(token, _parameters);
        if (!result.IsValid || result.SecurityToken is not JsonWebToken jwt)
            return null;

        return Guid.TryParse(jwt.Subject, out var userId) ? new ValidToken(userId, jwt.ValidTo) : null;
    }
}

public readonly record struct ValidToken(Guid UserId, DateTime ExpiresAtUtc);
