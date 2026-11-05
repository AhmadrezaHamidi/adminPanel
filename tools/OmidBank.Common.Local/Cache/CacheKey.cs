namespace OmidBank.Common.Cache;

/// <summary>Redis key formats (string.Format with the token / id). Names match Identity's calls.</summary>
public static class CacheKey
{
    public const string AdminCaptcha = "Admin:Captcha:{0}";
    public const string AdminActiveToken = "Admin:ActiveToken:{0}";
    public const string TosanUserSessionId = "Tosan:UserSessionId:{0}";
    public const string TosanSystemSessionId = "Tosan:SystemSessionId";
    public const string TosanLoginTemporaryUserSessionId = "Tosan:LoginTemporaryUserSessionId:{0}";
    public const string InitToken = "Identity:InitToken:{0}";
    public const string InitRandomString = "Identity:InitRandomString:{0}";
    public const string OtpRegisterUM = "Identity:OtpRegisterUM:{0}";
}
