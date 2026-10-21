using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Employees.Queries.SearchPersonnel;

public sealed class SearchPersonnelQueryHandler : PersonnelHandlerBase, IBaseHandler<SearchPersonnelQuery, BaseMessageResponse<FacilityPagedResponse<PersonnelListItemDto>>>
{
    public SearchPersonnelQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<FacilityPagedResponse<PersonnelListItemDto>>> Handle(SearchPersonnelQuery request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.PersonnelView, K.LoansCreate);
        var query = PersonnelRepository.Personnel.Where(p => p.CompanyId == company.Id && p.Status != PersonnelStatus.Deleted);
        if (request.Status != null) query = query.Where(p => p.Status == request.Status);
        var term = request.Term?.Trim();
        if (!string.IsNullOrEmpty(term))
            query = query.Where(p => p.FullName.Contains(term) || p.NationalCode.Contains(term) || p.Mobile.Contains(term) || p.PersonnelCode.Contains(term));
        if (request.HireDateFrom != null) query = query.Where(p => p.HireDate >= request.HireDateFrom);
        if (request.HireDateTo != null) query = query.Where(p => p.HireDate <= request.HireDateTo);
        if (request.OnlyAvailableForLoan)
            query = query.Where(p => p.Status == PersonnelStatus.Approved &&
                                     !LoanRepository.Requests.Any(l => l.PersonnelId == p.Id && LoanRequestRules.OpenStatuses.Contains(l.Status)));

        var (page, size) = Paging(request.Page, request.PageSize, defaultSize: 100);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(p => p.Priority).ThenBy(p => p.Id).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var locked = await LockedAsync(items.Select(p => p.Id).ToList(), ct);
        return Ok(Page(items.Select(p => p.ToListItem(locked.Contains(p.Id))).ToList(), total, page, size));
    }
}
