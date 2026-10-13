using FacilityService.Application.AdminPanel.Contracts;
using FacilityService.Application.AdminPanel.Contracts.Dashboard;
using FacilityService.Application.AdminPanel.Data;
using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.AdminPanel.Handlers;

/// <summary>
/// تب «داشبورد مدیریتی» — US-C3، B9، D7. همهٔ اعداد در دامنهٔ کاربر (ادمین/دیجیتال کل، شعبه شعبهٔ خود، مدیر شرکت خود).
/// ⚠ محاسبه در حافظه روی شرکت‌های دامنه؛ اگر تعداد شرکت‌ها زیاد شد، به View/گزارش دیتابیسی منتقل شود.
/// </summary>
public sealed class DashboardHandlers(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time)
    : FacilityPanelHandlerBase(db, user, time),
      IRequestHandler<GetDashboardQuery, FacilityBaseMessageResponse<DashboardDto>>,
      IRequestHandler<GetCompanyRankingQuery, FacilityBaseMessageResponse<IReadOnlyList<CompanyRankingDto>>>,
      IRequestHandler<ExportDashboardQuery, FacilityBaseMessageResponse<FileUpload>>
{
    private sealed record Data(List<Company> Companies, List<LoanRequest> Loans, Dictionary<int, SchemeSettings> Settings);

    /// <summary>شرکت‌های دامنه (حذف‌شده‌ها هم برای «شرکت‌های حذف‌شده») و درخواست‌های لغونشدهٔ آن‌ها.</summary>
    private async Task<Data> LoadAsync(long? companyId, string? branchCode, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var companies = Permissions.ScopeFor(K.DashboardView).Apply(Db.Companies.AsQueryable(), c => c.BranchCode, c => c.Id.ToString());
        if (companyId != null) companies = companies.Where(c => c.Id == companyId);
        if (!string.IsNullOrWhiteSpace(branchCode)) companies = companies.Where(c => c.BranchCode == branchCode);
        var list = await companies.Include(c => c.Plans).Include(c => c.Balances).Include(c => c.Cancellation).ToListAsync(ct);

        var ids = list.Select(c => c.Id).ToList();
        var loans = Db.LoanRequests.Where(l => ids.Contains(l.CompanyId) && l.Status != LoanRequestStatus.Cancelled);
        if (from is { } f) loans = loans.Where(l => l.CreatedAt >= f.ToDateTime(TimeOnly.MinValue));
        if (to is { } t) loans = loans.Where(l => l.CreatedAt < t.AddDays(1).ToDateTime(TimeOnly.MinValue));

        var schemeIds = list.Select(c => c.SchemeId).Distinct().ToList();
        var settings = await Db.SchemeSettings.Include(s => s.Plans).Where(s => schemeIds.Contains(s.SchemeId)).ToDictionaryAsync(s => s.SchemeId, ct);
        return new Data(list, await loans.ToListAsync(ct), settings);
    }

    public async Task<FacilityBaseMessageResponse<DashboardDto>> Handle(GetDashboardQuery request, CancellationToken ct)
    {
        var d = await LoadAsync(request.CompanyId, request.BranchCode, request.From, request.To, ct);
        var live = d.Companies.Where(c => !c.IsDeleted).ToList();
        var pending = d.Loans.Where(l => LoanRequest.OpenStatuses.Contains(l.Status)).ToList();
        var approved = d.Loans.Where(l => l.Status == LoanRequestStatus.Approved).ToList();
        var allocated = d.Loans.Where(l => !LoanRequest.ReleasedStatuses.Contains(l.Status)).GroupBy(l => l.CompanyId).ToDictionary(g => g.Key, g => g.Sum(l => l.Amount));
        var plans = d.Settings.Values.SelectMany(s => s.Plans).ToDictionary(p => p.Id);

        long Created(Company c) => d.Settings.TryGetValue(c.SchemeId, out var s)
            ? CreditRules.Calculate(s, c, PlansOf(c, s), new Dictionary<int, long>(), Today).Plans.Sum(p => p.CreatedCredit)
            : 0;

        var byBranch = Permissions.Can(K.DashboardView, FacilityResource.None);
        var groups = byBranch
            ? live.GroupBy(c => c.BranchCode).Select(g => (Id: g.Key, Title: $"شعبه {PersianText.Digits(g.Key)}", List: g.ToList()))
            : live.Select(c => (Id: c.Id.ToString(), Title: c.Name, List: new List<Company> { c }));

        var dto = new DashboardDto(
            new DashboardKpisDto(live.Count(c => c.Status == CompanyStatus.Active), d.Loans.Count, approved.Sum(l => l.Amount), pending.Sum(l => l.Amount)),
            new RequestStatusChartDto(approved.Count, pending.Count,
                d.Loans.Count(l => l.Status is LoanRequestStatus.RejectedByManager or LoanRequestStatus.RejectedByCredit or LoanRequestStatus.RejectedByDigital)),
            d.Loans.GroupBy(l => l.PlanId).Select(g => new PlanShareDto(g.Key, plans.TryGetValue(g.Key, out var p) ? p.Title : "", g.Count()))
                .OrderByDescending(x => x.RequestCount).ToList(),
            groups.Select(g => new CreditVsAllocatedDto(g.Id, g.Title, g.List.Sum(Created), g.List.Sum(c => allocated.GetValueOrDefault(c.Id)))).ToList(),
            live.GroupBy(c => Jalali.MonthKey(c.ContractDate)).OrderBy(g => g.Key)
                .Select(g => new ContractsByMonthDto(g.Key, g.Count(), g.Select(c => c.Name).ToList())).ToList(),
            live.Select(c => new MonthlyAllocationDto(c.Id, c.Name,
                d.Loans.Where(l => l.CompanyId == c.Id && !LoanRequest.ReleasedStatuses.Contains(l.Status))
                    .GroupBy(l => Jalali.MonthKey(DateOnly.FromDateTime(l.CreatedAt)))
                    .ToDictionary(g => g.Key, g => g.Sum(l => l.Amount)))).ToList(),
            Removed(d, allocated));
        return Ok(dto);
    }

    private static List<RemovedCompanyDto> Removed(Data d, IReadOnlyDictionary<long, long> allocated) =>
        d.Companies.Where(c => c.Status is CompanyStatus.Cancelled or CompanyStatus.Deleted or CompanyStatus.Expired).Select(c =>
        {
            var loans = d.Loans.Where(l => l.CompanyId == c.Id).ToList();
            var removedAt = c.DeletedAt ?? c.Cancellation?.CancelledAt ?? c.CreatedAt;
            return new RemovedCompanyDto(c.Id, c.Name, DateOnly.FromDateTime(removedAt), CreditRules.LastAverage(c),
                allocated.GetValueOrDefault(c.Id), loans.Count,
                loans.Count == 0 ? 0 : Math.Round(100m * loans.Count(l => l.Status == LoanRequestStatus.Approved) / loans.Count, 1));
        }).ToList();

    public async Task<FacilityBaseMessageResponse<IReadOnlyList<CompanyRankingDto>>> Handle(GetCompanyRankingQuery request, CancellationToken ct)
    {
        var d = await LoadAsync(null, null, null, null, ct);
        var live = d.Companies.Where(c => !c.IsDeleted).ToList();
        var ids = live.Select(c => c.Id).ToList();
        var personnel = await Db.Personnel.Where(p => ids.Contains(p.CompanyId) && p.Status != PersonnelStatus.Deleted)
            .GroupBy(p => p.CompanyId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

        var rows = live.Select(c =>
        {
            var loans = d.Loans.Where(l => l.CompanyId == c.Id && !LoanRequest.ReleasedStatuses.Contains(l.Status)
                                           && (request.Month == null || Jalali.MonthKey(DateOnly.FromDateTime(l.CreatedAt)) == request.Month)).ToList();
            var average = request.Month == null ? CreditRules.LastAverage(c) : c.Balances.FirstOrDefault(b => b.Month == request.Month)?.Amount;
            return (Company: c, Average: average, Allocated: loans.Sum(l => l.Amount), Requests: loans.Count, Personnel: personnel.GetValueOrDefault(c.Id));
        });
        rows = request.SortBy switch
        {
            CompanyRankingSort.AllocatedAmount => rows.OrderByDescending(r => r.Allocated),
            CompanyRankingSort.RequestCount => rows.OrderByDescending(r => r.Requests),
            CompanyRankingSort.PersonnelCount => rows.OrderByDescending(r => r.Personnel),
            _ => rows.OrderByDescending(r => r.Average ?? -1),
        };
        return Ok<IReadOnlyList<CompanyRankingDto>>(rows.Take(Math.Clamp(request.Top, 1, 500)).Select((r, i) =>
            new CompanyRankingDto(i + 1, r.Company.Id, r.Company.Name, r.Average, r.Allocated, r.Requests, r.Personnel, StatusTitles.Of(r.Company.Status))).ToList());
    }

    public async Task<FacilityBaseMessageResponse<FileUpload>> Handle(ExportDashboardQuery request, CancellationToken ct)
    {
        var d = await LoadAsync(null, null, null, null, ct);
        var live = d.Companies.Where(c => !c.IsDeleted).ToList();
        var names = d.Companies.ToDictionary(c => c.Id, c => c.Name);
        var plans = d.Settings.Values.SelectMany(s => s.Plans).ToDictionary(p => p.Id, p => p.Title);
        var stamp = Jalali.Format(Today).Replace('/', '-');

        switch (request.Report)
        {
            case DashboardExport.Companies:
                return Ok(Csv.File($"companies-{stamp}.csv",
                    ["نام شرکت", "شناسهٔ ملی", "شمارهٔ تفاهم‌نامه", "کد شعبه", "تاریخ قرارداد", "تعداد طرح", "دریافت حقوق از سپه", "وضعیت", "ثبت‌کننده"],
                    live.Select(c => new object?[] { c.Name, c.NationalId, c.AgreementNumber, c.BranchCode, c.ContractDate, c.Plans.Count, c.SalaryFromSepah, StatusTitles.Of(c.Status), c.Registrar.UserName })));

            case DashboardExport.Personnel:
            {
                var ids = live.Select(c => c.Id).ToList();
                var people = await Db.Personnel.Where(p => ids.Contains(p.CompanyId) && p.Status != PersonnelStatus.Deleted).OrderBy(p => p.CompanyId).ThenBy(p => p.Priority).ToListAsync(ct);
                // پرسنل تأییدنشده فقط برای نقش‌هایی که آن‌ها را می‌بینند (معیار پرسنل ۳)
                var seesAll = live.Where(c => CanOnAny(c, K.PersonnelCreate, K.PersonnelApprove, K.PersonnelEdit)).Select(c => c.Id).ToHashSet();
                return Ok(Csv.File($"personnel-{stamp}.csv",
                    ["شرکت", "اولویت", "نام و نام خانوادگی", "کد ملی", "موبایل", "کد پرسنلی", "تاریخ استخدام", "وضعیت"],
                    people.Where(p => p.Status == PersonnelStatus.Approved || seesAll.Contains(p.CompanyId))
                        .Select(p => new object?[] { names[p.CompanyId], p.Priority, p.FullName, p.NationalCode, p.Mobile, p.PersonnelCode, p.HireDate, StatusTitles.Of(p.Status) })));
            }

            case DashboardExport.LoanRequests:
            {
                var personIds = d.Loans.Select(l => l.PersonnelId).Distinct().ToList();
                var people = await Db.Personnel.Where(p => personIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.FullName, ct);
                return Ok(Csv.File($"loan-requests-{stamp}.csv",
                    ["شمارهٔ درخواست", "شرکت", "کد شعبه", "پرسنل", "طرح", "مبلغ (ریال)", "ترتیب پرداخت", "تاریخ ثبت", "تاریخ تصمیم", "وضعیت"],
                    d.Loans.OrderByDescending(l => l.Id).Select(l => new object?[] { l.Id, names[l.CompanyId], l.BranchCode, people.GetValueOrDefault(l.PersonnelId), plans.GetValueOrDefault(l.PlanId), l.Amount, l.PaymentOrder, l.CreatedAt, l.DecidedAt, StatusTitles.Of(l.Status) })));
            }

            case DashboardExport.MonthlyAverages:
                return Ok(Csv.File($"monthly-averages-{stamp}.csv", ["شرکت", "ماه", "میانگین موجودی (ریال)", "ثبت‌کننده", "زمان ثبت"],
                    live.SelectMany(c => c.Balances.OrderBy(b => b.Month).Select(b => new object?[] { c.Name, PersianText.Digits(b.Month), b.Amount, b.EditedBy.UserName, b.EditedAt }))));

            default:
                return Ok(Csv.File($"removed-companies-{stamp}.csv", ["شرکت", "تاریخ حذف/لغو", "آخرین میانگین", "مجموع تخصیص", "تعداد درخواست", "درصد تأیید"],
                    Removed(d, d.Loans.Where(l => !LoanRequest.ReleasedStatuses.Contains(l.Status)).GroupBy(l => l.CompanyId).ToDictionary(g => g.Key, g => g.Sum(l => l.Amount)))
                        .Select(r => new object?[] { r.CompanyName, r.RemovedAt, r.AverageBalance, r.AllocatedTotal, r.RequestCount, r.ApprovalRate })));
        }
    }
}
