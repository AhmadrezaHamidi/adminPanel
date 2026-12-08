namespace OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;

/// <summary>وضعیت نشست. نشست بسته‌شده دوباره باز نمی‌شود.</summary>
public enum EPanelSessionStatus
{
    /// <summary>باز؛ تا <see cref="PanelSession.ExpiresAt"/> قابل استفاده است.</summary>
    Active = 1,

    /// <summary>بسته شد؛ علت در <see cref="PanelSession.EndReason"/> است.</summary>
    Ended = 2
}
