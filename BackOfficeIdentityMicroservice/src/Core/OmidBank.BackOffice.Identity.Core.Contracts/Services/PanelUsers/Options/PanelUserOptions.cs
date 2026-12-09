namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Options;

public sealed class PanelUserOptions
{
    public const string SectionName = "PanelUsers";

    /// <summary>Off only in local development, where Shahkar is not reachable.</summary>
    public bool ShahkarEnabled { get; set; } = true;

    /// <summary>Hours a temporary password (admin reset or new user) stays valid. 0 = never expires.</summary>
    public int TemporaryPasswordHours { get; set; } = 48;

    public TimeSpan? TemporaryPasswordLifetime => TemporaryPasswordHours > 0 ? TimeSpan.FromHours(TemporaryPasswordHours) : null;

    /// <summary>
    /// SMS sent to the OLD number when a panel user's mobile changes; {0} is the last 4 digits of the NEW number.
    /// No user name in the text.
    /// </summary>
    public string MobileChangedTemplate { get; set; } =
        "شماره موبایل حساب پنل شما به ***{0} تغییر کرد. اگر خبر ندارید فوراً با پشتیبانی تماس بگیرید.";
}
