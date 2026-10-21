using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Approvals.Queries.GetPendingCounts;

public sealed class GetPendingCountsQueryHandler : ApprovalHandlerBase, IBaseHandler<GetPendingCountsQuery, BaseMessageResponse<PendingCountsDto>>
{
    public GetPendingCountsQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<PendingCountsDto>> Handle(GetPendingCountsQuery request, CancellationToken ct)
    {
        async Task<int?> Loans(string key, LoanRequestStatus status) =>
            Permissions.HasAnywhere(key) ? await ScopedLoans(key).CountAsync(l => l.Status == status, ct) : null;

        return Ok(new PendingCountsDto(
            await Loans(K.ManagerApprovalView, LoanRequestStatus.PendingManager),
            await Loans(K.CreditApprovalView, LoanRequestStatus.PendingCredit)));
    }
}
