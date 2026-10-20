using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace OmidBank.Common.JwtHelper;

/// <summary>HMAC-SHA256 tokens from "JwtSettings" (JwtSecretKey, Issuer, Audience, ExpirationMinutes).</summary>
public sealed class JwtService(IConfiguration configuration) : IJwtService
{
    private const int ValidCode = 702;
    private const int InvalidCode = 701;

    private SymmetricSecurityKey Key => new(Encoding.UTF8.GetBytes(configuration["JwtSettings:JwtSecretKey"]
        ?? throw new InvalidOperationException("JwtSettings:JwtSecretKey is not set")));

    public string GenerateAsync(int userId, string userName, string roleIds, string roleTitles, string menus) =>
        Create(
        [
            new Claim(nameof(JwtTokenClaims.UserId), userId.ToString()),
            new Claim(nameof(JwtTokenClaims.UserName), userName ?? string.Empty),
            new Claim(nameof(JwtTokenClaims.RoleIds), roleIds ?? "[]"),
            new Claim(nameof(JwtTokenClaims.RoleTitles), roleTitles ?? "[]"),
            new Claim(nameof(JwtTokenClaims.Menus), menus ?? "[]"),
        ], TimeSpan.FromMinutes(int.TryParse(configuration["JwtSettings:ExpirationMinutes"], out var m) ? m : 1440));

    public string GenerateAsync(int expireMinutes, string mobileNumber) =>
        Create([new Claim(nameof(RegisterTokenClaims.MobileNumber), mobileNumber ?? string.Empty)], TimeSpan.FromMinutes(expireMinutes));

    public Tuple<bool, string, JwtTokenClaims, int> ValidateToken(string token)
    {
        var principal = Validate(token);
        if (principal is null || !long.TryParse(principal.FindFirstValue(nameof(JwtTokenClaims.UserId)), out var userId))
            return new(false, "توکن نامعتبر است.", null, InvalidCode);

        return new(true, string.Empty, new JwtTokenClaims
        {
            UserId = userId,
            UserName = principal.FindFirstValue(nameof(JwtTokenClaims.UserName)),
            RoleIds = principal.FindFirstValue(nameof(JwtTokenClaims.RoleIds)),
            RoleTitles = principal.FindFirstValue(nameof(JwtTokenClaims.RoleTitles)),
            Menus = principal.FindFirstValue(nameof(JwtTokenClaims.Menus)),
        }, ValidCode);
    }

    public Tuple<RegisterTokenClaims, bool> ValidateRegisterToken(string token)
    {
        var principal = Validate(token);
        return principal is null
            ? new(null, false)
            : new(new RegisterTokenClaims { MobileNumber = principal.FindFirstValue(nameof(RegisterTokenClaims.MobileNumber)) }, true);
    }

    private string Create(IEnumerable<Claim> claims, TimeSpan lifetime)
    {
        var token = new JwtSecurityToken(
            configuration["JwtSettings:Issuer"],
            configuration["JwtSettings:Audience"],
            claims,
            expires: DateTime.UtcNow.Add(lifetime),
            signingCredentials: new SigningCredentials(Key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private ClaimsPrincipal Validate(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        try
        {
            return new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = Key,
                ValidateIssuer = !string.IsNullOrEmpty(configuration["JwtSettings:Issuer"]),
                ValidIssuer = configuration["JwtSettings:Issuer"],
                ValidateAudience = !string.IsNullOrEmpty(configuration["JwtSettings:Audience"]),
                ValidAudience = configuration["JwtSettings:Audience"],
                ClockSkew = TimeSpan.FromMinutes(1),
            }, out _);
        }
        catch (Exception exception) when (exception is SecurityTokenException or ArgumentException)
        {
            return null;
        }
    }
}
