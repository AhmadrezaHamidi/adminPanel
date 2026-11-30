using OmidBank.AdminPanel.Core.Domain.Approvals;

namespace OmidBank.AdminPanel.Core.Contracts.DAL.Approvals;

public interface IApprovalRequestsCommandRepository
{
    Task<ApprovalRequest?> RetrieveAsync(Guid businessId, CancellationToken ct = default);

    Task InsertAsync(ApprovalRequest request, CancellationToken ct = default);

    Task UpdateAsync(ApprovalRequest request, CancellationToken ct = default);

    /// <summary>درخواست‌های Pending که مهلتشان تا <paramref name="now"/> گذشته است (برای job انقضا).</summary>
    Task<IReadOnlyList<ApprovalRequest>> RetrievePendingDueAsync(DateTime now, int take, CancellationToken ct = default);

    /// <summary>فهرست درخواست‌ها، جدیدترین اول؛ فیلتر وضعیت اختیاری است.</summary>
    Task<(IReadOnlyList<ApprovalRequest> Items, int Total)> ListAsync(EApprovalStatus? status, int skip, int take, CancellationToken ct = default);
}
