namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Options;

public sealed class PanelUserOptions
{
    public const string SectionName = "PanelUsers";

    /// <summary>Off only in local development, where Shahkar is not reachable.</summary>
    public bool ShahkarEnabled { get; set; } = true;
}
