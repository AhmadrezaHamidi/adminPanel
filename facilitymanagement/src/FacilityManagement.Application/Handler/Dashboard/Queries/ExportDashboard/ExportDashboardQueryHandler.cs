using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Dashboard.Queries.ExportDashboard;

public sealed class ExportDashboardQueryHandler : DashboardHandlerBase, IBaseHandler<ExportDashboardQuery, BaseMessageResponse<FileContentDto>>
{
    public ExportDashboardQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<FileContentDto>> Handle(ExportDashboardQuery request, CancellationToken ct)
    {
        async Task<BaseMessageResponse<FileContentDto>> Sheet(string name, string sheet, IReadOnlyList<string> header, IEnumerable<IEnumerable<object?>> rows) =>
            Ok(await ExportAsync(name, Xlsx.Build(sheet, header, rows)));

        var d = await LoadAsync(null, null, null, null, ct);
        var live = d.Companies.Where(c => !c.IsDeleted).ToList();
        var names = d.Companies.ToDictionary(c => c.Id, c => c.Name);
        var plans = d.Settings.Values.SelectMany(s => s.Plans).ToDictionary(p => p.Id, p => p.Title);
        var stamp = Jalali.Format(Today).Replace('/', '-');

        switch (request.Report)
        {
            case DashboardExport.Companies:
                return await Sheet($"companies-{stamp}.xlsx", "شرکت‌ها",
                    new[] { "نام شرکت", "شناسهٔ ملی", "شمارهٔ تفاهم‌نامه", "کد شعبه", "تاریخ قرارداد", "تعداد طرح", "دریافت حقوق از سپه", "وضعیت", "ثبت‌کننده" },
                    live.Select(c => new object?[] { c.Name, c.NationalId, c.AgreementNumber, c.BranchCode, c.ContractDate, c.Plans.Count, c.SalaryFromSepah, StatusTitles.Of(c.Status), c.Registrar.UserName }));

            case DashboardExport.Personnel:
            {
                // پرسنل فقط برای کسی که دسترسی دیدن پرسنل همان شرکت را دارد (کاربر شعبه ندارد)؛
                // دسترسی خروجی داشبورد به‌تنهایی کد ملی و موبایل پرسنل را باز نمی‌کند.
                if (!Permissions.HasAnywhere(K.PersonnelView)) throw FacilityDomainException.Forbidden(FacilityAccess.ForbiddenMessage);
                var ids = live.Where(c => CanOn(K.PersonnelView, c)).Select(c => c.Id).ToList();
                var people = await PersonnelRepository.Personnel.Where(p => ids.Contains(p.CompanyId) && p.Status != PersonnelStatus.Deleted).OrderBy(p => p.CompanyId).ThenBy(p => p.Priority).ToListAsync(ct);
                return await Sheet($"personnel-{stamp}.xlsx", "پرسنل",
                    new[] { "شرکت", "اولویت", "نام و نام خانوادگی", "کد ملی", "موبایل", "کد پرسنلی", "تاریخ استخدام", "وضعیت" },
                    people.Select(p => new object?[] { names[p.CompanyId], p.Priority, p.FullName, p.NationalCode, p.Mobile, p.PersonnelCode, p.HireDate, StatusTitles.Of(p.Status) }));
            }

            case DashboardExport.LoanRequests:
            {
                var personIds = d.Loans.Select(l => l.PersonnelId).Distinct().ToList();
                var people = await PersonnelRepository.Personnel.Where(p => personIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.FullName, ct);
                return await Sheet($"loan-requests-{stamp}.xlsx", "درخواست‌های وام",
                    new[] { "شمارهٔ درخواست", "شرکت", "کد شعبه", "پرسنل", "طرح", "مبلغ (ریال)", "ترتیب پرداخت", "تاریخ ثبت", "تاریخ تصمیم", "وضعیت" },
                    d.Loans.OrderByDescending(l => l.Id).Select(l => new object?[] { l.Id, names[l.CompanyId], l.BranchCode, people.GetValueOrDefault(l.PersonnelId), plans.GetValueOrDefault(l.PlanId), l.Amount, l.PaymentOrder, l.CreatedAt, l.DecidedAt, StatusTitles.Of(l.Status) }));
            }

            case DashboardExport.MonthlyAverages:
                return await Sheet($"monthly-averages-{stamp}.xlsx", "میانگین‌های ماهانه",
                    new[] { "شرکت", "ماه", "میانگین موجودی (ریال)", "ثبت‌کننده", "زمان ثبت" },
                    live.SelectMany(c => c.Balances.OrderBy(b => b.Month).Select(b => new object?[] { c.Name, b.Month, b.Amount, b.EditedBy.UserName, b.EditedAt })));

            default:
                return await Sheet($"removed-companies-{stamp}.xlsx", "شرکت‌های حذف‌شده",
                    new[] { "شرکت", "علت", "تاریخ حذف/لغو", "آخرین میانگین (ریال)", "مجموع تخصیص (ریال)", "تعداد درخواست", "درصد تأیید" },
                    Removed(d, d.Loans.Where(l => !LoanRequestRules.ReleasedStatuses.Contains(l.Status)).GroupBy(l => l.CompanyId).ToDictionary(g => g.Key, g => g.Sum(l => l.Amount)))
                        .Select(r => new object?[] { r.CompanyName, RemovalTitle(r.RemovalKind), r.RemovedAt, r.AverageBalance, r.AllocatedTotal, r.RequestCount, r.ApprovalRate }));
        }
    }

    private static string RemovalTitle(CompanyStatus status) => status switch
    {
        CompanyStatus.Cancelled => "لغو قرارداد",
        CompanyStatus.Expired => "انقضای قرارداد",
        _ => "حذف شرکت",
    };
}
