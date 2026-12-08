namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Otp.Options;

/// <summary>The "Otp" section.</summary>
public class OtpOptions
{
    public const string SectionName = "Otp";

    /// <summary>
    /// Development and Staging only: every code is <see cref="TestCode"/> and no SMS is sent. The Host refuses to start
    /// with it in Production.
    /// </summary>
    public bool TestMode { get; set; }

    public string TestCode { get; set; } = "123456";
}
