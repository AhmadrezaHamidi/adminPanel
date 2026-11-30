namespace OmidBank.IdentityAdmin.Resource.Globals.Errors;

public static class IdentityAdminErrorCodes
{
    public const string RequestInvalid = "IdentityAdmin-RequestInvalid";
    public const string Unauthorized = "IdentityAdmin-Unauthorized";
    public const string ConcurrencyConflict = "IdentityAdmin-Conflict";
    public const string PanelUserNotFound = "PanelUser-NotFound";
    public const string PanelUserDuplicated = "PanelUser-Duplicate";
    public const string PanelUserRejected = "PanelUser-Rejected";
    public const string ShahkarMismatch = "Shahkar-Mismatch";
    public const string ShahkarUnavailable = "Shahkar-Unavailable";
    public const string RoleNotFound = "Role-NotFound";
    public const string RoleDuplicated = "Role-Duplicate";
    public const string RoleRejected = "Role-Rejected";
    public const string PermissionNotFound = "Permission-NotFound";
    public const string PermissionDuplicated = "Permission-Duplicate";
    public const string PermissionRejected = "Permission-Rejected";
    public const string LoginFailed = "Login-Failed";
    public const string LoginThrottled = "Login-TooManyRequests";
    public const string LoginRejected = "Login-Rejected";
    public const string CaptchaInvalid = "Login-CaptchaInvalid";
    public const string OtpWrong = "Login-OtpWrong";
    public const string OtpLocked = "Login-OtpLocked";
    public const string OtpSendFailed = "Login-OtpSendFailed";
    public const string SessionInvalid = "Session-Invalid";
}
