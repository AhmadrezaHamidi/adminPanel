namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>The API routes, in one place.</summary>
public static class Routes
{
    public static class Auth
    {
        private const string Base = "api/v1/authentication";
        public const string Captcha = $"{Base}/captcha";
        public const string Login = $"{Base}/login";
        public const string LoginChangePassword = $"{Base}/login/change-password";
        public const string LoginOtp = $"{Base}/login/otp";
        public const string ResendOtp = $"{Base}/login/otp/resend";
        public const string Logout = $"{Base}/logout";
        public const string MyPassword = $"{Base}/my-password";
        public const string StepUp = $"{Base}/step-up";
    }

    public const string Me = "api/v1/panel-access/me";
    public const string PanelUsers = "api/v1/panel-users";
    public const string Roles = "api/v1/roles";
    public const string RoleMatrix = "api/v1/roles/access-matrix";
    public const string Permissions = "api/v1/permissions";
    public const string Applications = "api/v1/applications";
    public const string Branches = "api/v1/branches";
    public const string AccessReviews = "api/v1/access-reviews";
    public const string SecurityEvents = "api/v1/security-events";
}
