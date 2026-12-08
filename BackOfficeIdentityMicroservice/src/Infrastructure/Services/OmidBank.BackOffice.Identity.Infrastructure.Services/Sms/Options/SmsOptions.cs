namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Sms.Options;

/// <summary>
/// The "Sms" section: OmidTech's send endpoint. The request body below follows SendActivationCodeFromThirdPartyOmidTech;
/// check the field names against the real API before release.
/// </summary>
public class SmsOptions
{
    public const string SectionName = "Sms";
    public const string HttpClientName = "Sms";

    public string BaseUrl { get; set; } = string.Empty;
    public string SendPath { get; set; } = "/api/sms/send-activation-code";
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>{0} is the code.</summary>
    public string LoginTemplate { get; set; } = "کد ورود پنل: {0}";

    public int TimeoutSeconds { get; set; } = 10;
}
