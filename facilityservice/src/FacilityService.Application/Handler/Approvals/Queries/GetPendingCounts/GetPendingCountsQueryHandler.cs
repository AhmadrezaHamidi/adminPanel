using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using FacilityService.Contracts.Common;
using FacilityService.Contracts.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.Handler.Approvals.Queries.GetPendingCounts;

public sealed class GetPendingCountsQueryHandler(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time)
    : ApprovalHandlerBase(db, user, time), IRequestHandler<GetPendingCountsQuery, FacilityBaseMessageResponse<PendingCountsDto>>
{
    public async Task<FacilityBaseMessageResponse<PendingCountsDto>> Handle(GetPendingCountsQuery request, CancellationToken ct)
    {
        async Task<int?> Loans(string key, LoanRequestStatus status) =>
            Permissions.HasAnywhere(key) ? await ScopedLoans(key).CountAsync(l => l.Status == status, ct) : null;

        return Ok(new PendingCountsDto(
            await Loans(K.ManagerApprovalView, LoanRequestStatus.PendingManager),
            await Loans(K.CreditApprovalView, LoanRequestStatus.PendingCredit)));
    }
}
