namespace OmidBank.Common.JwtHelper;

public interface IJwtService
{
    /// <summary>Panel token with the user and the JSON lists of role ids, role titles and menus.</summary>
    string GenerateAsync(int userId, string userName, string roleIds, string roleTitles, string menus);

    /// <summary>Short register token for a mobile number.</summary>
    string GenerateAsync(int expireMinutes, string mobileNumber);

    /// <summary>(valid, message, claims, code) - code 702 = valid.</summary>
    Tuple<bool, string, JwtTokenClaims, int> ValidateToken(string token);

    /// <summary>(claims, valid).</summary>
    Tuple<RegisterTokenClaims, bool> ValidateRegisterToken(string token);
}
