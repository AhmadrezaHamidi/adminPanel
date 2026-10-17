using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using FacilityService.Contracts.Common;
using FacilityService.Contracts.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.Handler.Dashboard.Queries.GetDashboard;

public sealed class GetDashboardQueryHandler(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time)
    : DashboardHandlerBase(db, user, time), IRequestHandler<GetDashboardQuery, FacilityBaseMessageResponse<DashboardDto>>
{
    public async Task<FacilityBaseMessageResponse<DashboardDto>> Handle(GetDashboardQuery request, CancellationToken ct)
    {
        var d = await LoadAsync(request.CompanyId, request.BranchCode, request.From, request.To, ct);

        // سه Query تجمیعی به‌جای خواندن همهٔ درخواست‌ها: (شرکت، وضعیت)، طرح، (شرکت، روز)
        var rows = await StatusRowsAsync(d, ct);
        var planShares = await PlanSharesAsync(d, ct);
        var days = await AllocationDaysAsync(d, ct);

        var live = d.Companies.Where(c => !c.IsDeleted).ToList();
        var stats = StatsOf(rows);
        var plans = d.Settings.Values.SelectMany(s => s.Plans).ToDictionary(p => p.Id);

        var approved = rows.Where(r => r.Status == LoanRequestStatus.Approved).ToList();
        var pending = rows.Where(r => LoanRequest.OpenStatuses.Contains(r.Status)).ToList();
        var rejected = rows.Where(r => r.Status is LoanRequestStatus.RejectedByManager or LoanRequestStatus.RejectedByCredit or LoanRequestStatus.RejectedByDigital);

        long Created(Company c) => d.Settings.TryGetValue(c.SchemeId, out var s)
            ? CreditRules.Calculate(s, c, PlansOf(c, s), new Dictionary<int, long>(), Today).Plans.Sum(p => p.CreatedCredit)
            : 0;

        long Allocated(long companyId) => stats.TryGetValue(companyId, out var s) ? s.Allocated : 0;

        var byBranch = Permissions.Can(K.DashboardView, FacilityResource.None);
        var groups = byBranch
            ? live.GroupBy(c => c.BranchCode).Select(g => (Id: g.Key, Title: $"شعبه {PersianText.Digits(g.Key)}", List: g.ToList()))
            : live.Select(c => (Id: c.Id.ToString(), Title: c.Name, List: new List<Company> { c }));

        var daysByCompany = days.ToLookup(r => r.CompanyId);

        var dto = new DashboardDto(
            new DashboardKpisDto(live.Count(c => c.Status == CompanyStatus.Active), rows.Sum(r => r.Count), approved.Sum(r => r.Amount), pending.Sum(r => r.Amount)),
            new RequestStatusChartDto(approved.Sum(r => r.Count), pending.Sum(r => r.Count), rejected.Sum(r => r.Count)),
            planShares.Select(p => new PlanShareDto(p.PlanId, plans.TryGetValue(p.PlanId, out var plan) ? plan.Title : "", p.Count)).ToList(),
            groups.Select(g => new CreditVsAllocatedDto(g.Id, g.Title, g.List.Sum(Created), g.List.Sum(c => Allocated(c.Id)))).ToList(),
            live.GroupBy(c => Jalali.MonthKey(c.ContractDate)).OrderBy(g => g.Key)
                .Select(g => new ContractsByMonthDto(g.Key, g.Count(), g.Select(c => c.Name).ToList())).ToList(),
            live.Select(c => new MonthlyAllocationDto(c.Id, c.Name,
                daysByCompany[c.Id].OrderBy(r => r.Day).GroupBy(r => MonthOf(r.Day))
                    .ToDictionary(g => g.Key, g => g.Sum(r => r.Amount)))).ToList(),
            Removed(d, stats));
        return Ok(dto);
    }

    /// <summary>تعداد درخواست هر طرح؛ هم‌تعدادها به ترتیب اولین درخواست (مثل ترتیب خواندن قبلی).</summary>
    private static async Task<List<(int PlanId, int Count)>> PlanSharesAsync(Data d, CancellationToken ct) =>
        (await d.Loans.GroupBy(l => l.PlanId)
            .Select(g => new { PlanId = g.Key, Count = g.Count(), First = g.Min(l => l.Id) })
            .OrderByDescending(x => x.Count).ThenBy(x => x.First)
            .ToListAsync(ct))
        .Select(x => (x.PlanId, x.Count)).ToList();
}
