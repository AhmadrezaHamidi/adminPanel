namespace OmidBank.BackOffice.Identity.Endpoints.Host.Development;

/// <summary>The "Development" section. Read only when the environment is Development.</summary>
public class DevelopmentOptions
{
    public const string SectionName = "Development";

    /// <summary>
    /// Mock every external call (SMS with the fixed code 123456, Shahkar). Default true; false only to try the real
    /// providers from a developer machine. Outside Development it is refused at start.
    /// </summary>
    public bool UseMocks { get; set; } = true;

    /// <summary>Apply the EF migrations at start, so a fresh local database needs no separate --migrate run.</summary>
    public bool ApplyMigrations { get; set; }

    /// <summary>Insert this service's permissions, a «مدیر سیستم» role and a first admin when the admin does not exist.</summary>
    public bool SeedData { get; set; }

    /// <summary>Not "admin": that name is reserved (pentest AUTH-08).</summary>
    public string AdminUserName { get; set; } = "panel.owner";

    /// <summary>Temporary: the first login asks for a new one (MustChangePassword).</summary>
    public string AdminPassword { get; set; } = string.Empty;

    public string AdminNationalCode { get; set; } = "0499370899";
    public string AdminMobile { get; set; } = "09120000000";
}
