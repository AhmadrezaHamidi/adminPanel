namespace OmidBank.BackOffice.Identity.Resource.Globals.Errors;

public static class BackOfficeIdentityErrorCodes
{
    // Code values kept from before the rename to BackOffice.Identity: clients may already match on them.
    public const string RequestInvalid = "AdminPanel-RequestInvalid";
    public const string Unauthorized = "AdminPanel-Unauthorized";
    public const string ConcurrencyConflict = "AdminPanel-Conflict";
    public const string RouteNotFound = "AdminPanel-NotFound";
    public const string MethodNotAllowed = "AdminPanel-MethodNotAllowed";
    public const string TooManyRequests = "AdminPanel-TooManyRequests";
    public const string InternalError = "AdminPanel-InternalError";
    public const string PanelUserNotFound = "PanelUser-NotFound";
    public const string PanelUserDuplicated = "PanelUser-Duplicate";
    public const string PanelUserRejected = "PanelUser-Rejected";
    public const string PanelUserSmsFailed = "PanelUser-SmsFailed";
    public const string PanelUserResetNeedsAnotherAdmin = "PanelUser-ResetNeedsAnotherAdmin";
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

    /// <summary>Too many wrong codes for this user across challenges: the SMS step is locked for a while (Retry-After).</summary>
    public const string OtpUserLocked = "Login-OtpUserLocked";

    /// <summary>The user's login SMS for today are used up (Retry-After = until midnight).</summary>
    public const string OtpDailySmsLimit = "Login-OtpDailySmsLimit";
    public const string SessionInvalid = "Session-Invalid";
    public const string AccessReviewNotFound = "AccessReview-NotFound";
    public const string AccessReviewRejected = "AccessReview-Rejected";
    public const string ApplicationNotFound = "Application-NotFound";
    public const string ApplicationDuplicated = "Application-Duplicate";
    public const string ApplicationRejected = "Application-Rejected";
    public const string BranchNotFound = "Branch-NotFound";
    public const string BranchDuplicated = "Branch-Duplicate";
    public const string BranchRejected = "Branch-Rejected";
}
