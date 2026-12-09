namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Options;

public sealed class PanelUserOptions
{
    public const string SectionName = "PanelUsers";

    /// <summary>Off only in local development, where Shahkar is not reachable.</summary>
    public bool ShahkarEnabled { get; set; } = true;

    /// <summary>Hours a temporary password (admin reset or new user) stays valid. 0 = never expires.</summary>
    public int TemporaryPasswordHours { get; set; } = 48;

    public TimeSpan? TemporaryPasswordLifetime => TemporaryPasswordHours > 0 ? TimeSpan.FromHours(TemporaryPasswordHours) : null;
}
