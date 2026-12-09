namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Notices;

/// <summary>Section <c>Notices</c>: SMS to the user after a login or a password change.</summary>
public sealed class NoticeOptions
{
    public const string SectionName = "Notices";

    public bool LoginEnabled { get; set; } = true;
    public bool PasswordChangedEnabled { get; set; } = true;

    /// <summary>{0} = time, {1} = IP.</summary>
    public string LoginTemplate { get; set; } = "ورود به پنل در {0} از IP {1}. اگر شما نبودید به امنیت اطلاع دهید.";

    /// <summary>{0} = time.</summary>
    public string PasswordChangedTemplate { get; set; } = "رمز پنل شما در {0} تغییر کرد. اگر شما نبودید به امنیت اطلاع دهید.";
}
