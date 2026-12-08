namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Options;

/// <summary>
/// Segregation of duties (section <c>Sod</c>): pairs of roles or groups (BusinessId) one user may not hold together,
/// e.g. <c>"Sod": { "Conflicts": [ { "First": "…", "Second": "…" } ] }</c>. Empty = no rule.
/// </summary>
public sealed class SodOptions
{
    public const string SectionName = "Sod";

    public List<SodConflict> Conflicts { get; set; } = [];
}

public sealed class SodConflict
{
    public Guid First { get; set; }

    public Guid Second { get; set; }
}
