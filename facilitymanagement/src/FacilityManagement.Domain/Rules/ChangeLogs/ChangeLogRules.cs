namespace FacilityManagement.Domain.Rules;

/// <summary>قاعده‌های گزارش تغییرات (ChangeLogEntity).</summary>
public static class ChangeLogRules
{
    public static ChangeLogEntity Create(DateTime at, Registrar user, ChangeLogCategory category, string action, string details,
        string? before, string? after, CompanyEntity? company, string? restoreKind = null, string? restorePayload = null) => new ChangeLogEntity
    {
        At = at,
        UserId = user.PanelUserId,
        User = user,
        Category = category,
        Action = action,
        Details = details.Length > 2000 ? details.Substring(0, 2000) : details,
        Before = before,
        After = after,
        Company = company,
        BranchCode = company?.BranchCode,
        RestoreKind = restoreKind,
        RestorePayload = restorePayload,
    };

    public static void MarkRestored(this ChangeLogEntity log, DateTime at)
    {
        if (!log.CanRestore) throw new FacilityDomainException("این عملیات قابل بازگردانی نیست.");
        log.RestoredAt = at;
    }
}
