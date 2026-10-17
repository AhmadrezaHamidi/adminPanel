using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using FacilityService.Contracts.Common;
using FacilityService.Contracts.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.Handler.Dashboard.Shared;

/// <summary>
/// عضوهای مشترک Handlerهای این بخش (قبلاً در DashboardHandlers).
/// شرکت‌ها و تنظیمات طرح در حافظه می‌آیند (تعدادشان به تعداد شرکت است و قواعد اعتبار <see cref="CreditRules"/> به Entity نیاز دارد)،
/// ولی درخواست‌های وام هیچ‌وقت entity‌به‌entity خوانده نمی‌شوند: جمع‌ها در خود دیتابیس با GroupBy/Count/Sum ساخته می‌شوند.
/// </summary>
public abstract class DashboardHandlerBase(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time) : FacilityPanelHandlerBase(db, user, time)
{
    /// <param name="Loans">Query درخواست‌های لغونشدهٔ شرکت‌های دامنه (و بازهٔ تاریخ)؛ هنوز اجرا نشده.</param>
    protected sealed record Data(List<Company> Companies, IQueryable<LoanRequest> Loans, Dictionary<int, SchemeSettings> Settings);

    /// <summary>جمع مبلغ و تعداد درخواست‌های یک شرکت در یک وضعیت.</summary>
    protected sealed record StatusRow(long CompanyId, LoanRequestStatus Status, int Count, long Amount);

    /// <summary>آمار درخواست‌های یک شرکت: همه، تأییدشده، و مجموع تخصیص (ردنشده/لغونشده).</summary>
    protected sealed record CompanyLoanStats(int Requests, int Approved, long Allocated);

    /// <summary>جمع تخصیص یک شرکت در یک روز (برای ساخت ماه شمسی در حافظه؛ ماه شمسی با ماه میلادی هم‌مرز نیست).</summary>
    protected sealed record DayRow(long CompanyId, DateTime Day, int Count, long Amount);

    /// <summary>شرکت‌های دامنه (حذف‌شده‌ها هم برای «شرکت‌های حذف‌شده») و Query درخواست‌های لغونشدهٔ آن‌ها.</summary>
    protected async Task<Data> LoadAsync(long? companyId, string? branchCode, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var scoped = Permissions.ScopeFor(K.DashboardView).Apply(Db.Companies.AsQueryable(), c => c.BranchCode, c => c.Id.ToString());
        if (companyId != null) scoped = scoped.Where(c => c.Id == companyId);
        if (!string.IsNullOrWhiteSpace(branchCode)) scoped = scoped.Where(c => c.BranchCode == branchCode);
        var list = await scoped.AsNoTracking().Include(c => c.Plans).Include(c => c.Balances).Include(c => c.Cancellation).ToListAsync(ct);

        // شناسهٔ شرکت‌ها Subquery است، نه فهرست پارامتر؛ پس با زیاد شدن شرکت‌ها حدی ندارد.
        var scopedIds = scoped.Select(c => c.Id);
        var loans = Db.LoanRequests.AsNoTracking().Where(l => scopedIds.Contains(l.CompanyId) && l.Status != LoanRequestStatus.Cancelled);
        if (from is { } f) loans = loans.Where(l => l.CreatedAt >= f.ToDateTime(TimeOnly.MinValue));
        if (to is { } t) loans = loans.Where(l => l.CreatedAt < t.AddDays(1).ToDateTime(TimeOnly.MinValue));

        var schemeIds = list.Select(c => c.SchemeId).Distinct().ToList();
        var settings = await Db.SchemeSettings.AsNoTracking().Include(s => s.Plans).Where(s => schemeIds.Contains(s.SchemeId)).ToDictionaryAsync(s => s.SchemeId, ct);
        return new Data(list, loans, settings);
    }

    /// <summary>یک Query: تعداد و جمع مبلغ به‌ازای (شرکت، وضعیت). همهٔ KPIها و آمار شرکت‌ها از همین ردیف‌ها ساخته می‌شود.</summary>
    protected static async Task<List<StatusRow>> StatusRowsAsync(Data d, CancellationToken ct) =>
        (await d.Loans.GroupBy(l => new { l.CompanyId, l.Status })
            .Select(g => new { g.Key.CompanyId, g.Key.Status, Count = g.Count(), Amount = g.Sum(l => l.Amount) })
            .ToListAsync(ct))
        .Select(r => new StatusRow(r.CompanyId, r.Status, r.Count, r.Amount)).ToList();

    /// <summary>آمار هر شرکت از ردیف‌های وضعیت. تخصیص = وضعیت‌هایی که از اعتبار کم می‌شوند (<see cref="LoanRequest.ReleasedStatuses"/> نه).</summary>
    protected static Dictionary<long, CompanyLoanStats> StatsOf(IEnumerable<StatusRow> rows) =>
        rows.GroupBy(r => r.CompanyId).ToDictionary(g => g.Key, g => new CompanyLoanStats(
            g.Sum(r => r.Count),
            g.Where(r => r.Status == LoanRequestStatus.Approved).Sum(r => r.Count),
            g.Where(r => !LoanRequest.ReleasedStatuses.Contains(r.Status)).Sum(r => r.Amount)));

    /// <summary>تعداد و جمع تخصیص (ردنشده/لغونشده) به‌ازای (شرکت، روز).</summary>
    protected static async Task<List<DayRow>> AllocationDaysAsync(Data d, CancellationToken ct) =>
        (await d.Loans.Where(l => !LoanRequest.ReleasedStatuses.Contains(l.Status))
            .GroupBy(l => new { l.CompanyId, Day = l.CreatedAt.Date })
            .Select(g => new { g.Key.CompanyId, g.Key.Day, Count = g.Count(), Amount = g.Sum(l => l.Amount) })
            .ToListAsync(ct))
        .Select(r => new DayRow(r.CompanyId, r.Day, r.Count, r.Amount)).ToList();

    /// <summary>کلید ماه شمسی (۱۴۰۵/۰۷) یک روز میلادی.</summary>
    protected static string MonthOf(DateTime day) => Jalali.MonthKey(DateOnly.FromDateTime(day));

    protected static List<RemovedCompanyDto> Removed(Data d, IReadOnlyDictionary<long, CompanyLoanStats> stats) =>
        d.Companies.Where(c => c.Status is CompanyStatus.Cancelled or CompanyStatus.Deleted or CompanyStatus.Expired).Select(c =>
        {
            var s = stats.GetValueOrDefault(c.Id) ?? new CompanyLoanStats(0, 0, 0);
            var removedAt = c.DeletedAt ?? c.Cancellation?.CancelledAt ?? c.CreatedAt;
            return new RemovedCompanyDto(c.Id, c.Name, DateOnly.FromDateTime(removedAt), CreditRules.LastAverage(c),
                s.Allocated, s.Requests,
                s.Requests == 0 ? 0 : Math.Round(100m * s.Approved / s.Requests, 1));
        }).ToList();
}
