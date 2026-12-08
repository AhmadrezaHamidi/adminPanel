namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Shahkar.Options;

/// <summary>The "Shahkar" section. Turned on per environment by PanelUsers:ShahkarEnabled.</summary>
public class ShahkarOptions
{
    public const string SectionName = "Shahkar";
    public const string HttpClientName = "Shahkar";

    public string BaseUrl { get; set; } = string.Empty;
    public string MatchPath { get; set; } = "/api/shahkar/match";
    public string ApiKey { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 10;
}
