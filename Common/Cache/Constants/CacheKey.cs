namespace OmidBank.Common.Cache.Constants;

public static class CacheKey
{
    public const string TosanUserSessionId = "Token:Tosan:UserToken:{0}";
    public const string TosanLoginTemporaryUserSessionId = "Token:Tosan:LoginTemporaryToken:{0}";
    public const string TosanSystemSessionId = @"Token:Tosan:System";
    public const string TosanUserTwoPhaseSessionId = "Token:Tosan:UserTwoPhaseToken:{0}";
    public const string ChangeFirstPasswordOtp = "ChangeFirstPasswordOtp:{0}-{1}";
    public const string OtpRegisterUM = "OtpRegisterUM:{0}";
    public const string MetaboomToken = "MetaboomToken";
    public const string MobineNetToken = "MobinNetToken";
    public const string PaymanToken = "Payman:Token";
    public const string PaymanLock = "Payman:Token:Lock";
    public const string DefaultDepositNumber = "Default:DepositNumber:{0}";
    public const string InitToken = "Init:InitToken:{0}";
    public const string InitRandomString = "Init:RandomString:{0}";
    public const string GrantFacilityProcessing = "GrantFacility:Processing:{0}";    
    #region V3

    public const string Admin = "Admin:";

    public const string AdminActiveToken = Admin + "ActiveToken-UserId:{0}";
    public const string AdminLoginOtp = Admin + "Login:Otp-Tracker:{0}";
    public const string AdminCaptcha = Admin + "Captcha:{0}";
    public const string ServiceSetting = "ServiceSetting:{0}";
    
    #endregion
}
