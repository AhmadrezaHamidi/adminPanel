using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Approvals.Queries.GetApprovalQueue;

public sealed class GetApprovalQueueQueryHandler : ApprovalHandlerBase, IBaseHandler<GetApprovalQueueQuery, BaseMessageResponse<FacilityPagedResponse<LoanRequestListItemDto>>>
{
    public GetApprovalQueueQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<FacilityPagedResponse<LoanRequestListItemDto>>> Handle(GetApprovalQueueQuery request, CancellationToken ct)
    {
        var query = ScopedLoans(ViewKey(request.Stage));
        if (request.CompanyId != null) query = query.Where(l => l.CompanyId == request.CompanyId);
        if (request.Status is { } s && !StageStatuses(request.Stage).Contains(s))
            throw Invalid("این وضعیت در صف این مرحله نیست.");
        var statuses = request.Status is { } st ? new[] { st } : DefaultStatuses(request.Stage);
        query = query.Where(l => statuses.Contains(l.Status));
        var term = request.Term?.Trim();
        if (!string.IsNullOrEmpty(term))
            query = query.Where(l => PersonnelRepository.Personnel.Any(p => p.Id == l.PersonnelId && (p.FullName.Contains(term) || p.PersonnelCode.Contains(term))));

        var (page, size) = Paging(request.Page, request.PageSize);
        var total = await query.CountAsync(ct);
        var items = await query
            // فیدبک میثاق: در انتظار ← تأییدشده (اول آن‌هایی که مرحلهٔ پس از تأیید ندارند) ← ردشده
            .OrderBy(l => l.Status == LoanRequestStatus.PendingManager || l.Status == LoanRequestStatus.PendingCredit ? 0
                : l.Status == LoanRequestStatus.Approved ? 1 : 2)
            .ThenBy(l => l.PostStage != null)
            .ThenBy(l => l.CompanyId).ThenBy(l => l.PaymentOrder).ThenByDescending(l => l.Id)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return Ok(Page(await LoanItemsAsync(items, ct), total, page, size));
    }
}
