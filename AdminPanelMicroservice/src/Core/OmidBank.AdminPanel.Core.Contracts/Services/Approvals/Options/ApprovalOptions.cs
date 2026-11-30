namespace OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Options;

public sealed class ApprovalOptions
{
    public const string SectionName = "Approvals";

    /// <summary>مهلت تصمیم برای هر درخواست؛ بعد از آن Expired می‌شود.</summary>
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromDays(2);
}
