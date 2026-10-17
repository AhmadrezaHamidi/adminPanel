namespace FacilityService.Domain.AdminPanel;

public sealed record EligibilityBanner(EligibilityStatus Status, string Message, int? AllowedDayOfMonth);

public sealed record PlanCredit(
    SchemePlan Plan, long ShareOfAverage, long CreatedCredit, long Allocated, long RemainingThisMonth);

public sealed record CompanyCredit(
    DateOnly BaseDate, EligibilityBanner Banner, long MonthRemainingCredit, long TotalAverageBase, long? CurrentMonthAverage,
    IReadOnlyList<PlanCredit> Plans);

public sealed record Hint(HintLevel Level, string Text);

public sealed record LoanPreview(int SelectedCount, long Total, long RemainingCredit, bool IsAllowed, int? MaxCoverablePeople,
    long? SuggestedMaxAmount, IReadOnlyList<Hint> Messages);

/// <summary>
/// قواعد اعتبار طرح — همان فرمول‌های نمونهٔ پنل (planCreatedCumulative، eligibilityInfo، updateReqSuggestion) و بک‌اند شبیه‌سازی‌شدهٔ فرانت:
///   اعتبار ایجادشدهٔ هر طرح = درصد قابل استفاده × ضریب حقوق × مجموع میانگین‌های مثبت × سهم طرح (۱ ÷ تعداد طرح‌های شرکت)
///   مانده = اعتبار ایجادشده − مجموع درخواست‌های ردنشده و لغونشدهٔ همان طرح
/// ⚠ Q: سند فرمول را صریح نگفته؛ این همان نمونهٔ پنل است.
/// </summary>
public static class CreditRules
{
    /// <param name="plans">طرح‌های تفاهم‌نامهٔ شرکت به ترتیب ثبت</param>
    /// <param name="allocatedByPlan">مجموع مبلغ درخواست‌های ردنشده/لغونشده به تفکیک طرح</param>
    public static CompanyCredit Calculate(SchemeSettings settings, Company company, IReadOnlyList<SchemePlan> plans,
        IReadOnlyDictionary<int, long> allocatedByPlan, DateOnly baseDate)
    {
        var multiplier = settings.MultiplierFor(company.SalaryFromSepah);
        var sumAverages = company.Balances.Where(b => b.Amount > 0).Sum(b => b.Amount);
        var share = 1m / Math.Max(1, plans.Count);

        var rows = plans.Select(p =>
        {
            var created = Round(p.UsablePercent / 100m * multiplier * sumAverages * share);
            var allocated = allocatedByPlan.GetValueOrDefault(p.Id);
            return new PlanCredit(p, Round(sumAverages * share), created, allocated, Math.Max(0, created - allocated));
        }).ToList();

        return new CompanyCredit(baseDate, Banner(settings, company, baseDate), rows.Sum(r => r.RemainingThisMonth), sumAverages,
            LastAverage(company), rows);
    }

    /// <summary>بنر «هشدارهای وضعیت واجد شرایط بودن» بالای تب تخصیص وام.</summary>
    public static EligibilityBanner Banner(SchemeSettings settings, Company company, DateOnly baseDate)
    {
        if (company.Status != CompanyStatus.Active || company.IsDeleted)
            return new(EligibilityStatus.ContractInactive, "قرارداد این شرکت فعال نیست.", null);

        var lastUsableDay = Jalali.AddMonths(company.ContractDate, settings.ContractDurationMonths + settings.GraceMonthsAfterExpiry);
        if (baseDate > lastUsableDay)
            return new(EligibilityStatus.ContractInactive, "قرارداد این شرکت منقضی شده و مهلت استفاده از مانده اعتبار تمام شده است.", null);

        if (Jalali.WholeMonthsBetween(company.ContractDate, baseDate) < settings.PersonnelIntroductionDelayMonths)
            return new(EligibilityStatus.IntroductionNotYetAllowed,
                "شرکت هنوز به مهلت معرفی پرسنل نرسیده و مجاز به معرفی پرسنل برای وام نیست.", null);

        var day = Jalali.DayOf(company.AccountOpeningDate);
        if (Jalali.DayOf(baseDate) != day)
            return new(EligibilityStatus.NotTransferDay,
                $"امروز روز مجاز انتقال اعتبار نیست. انتقال فقط در روز «{PersianText.Number(day)}» هر ماه (مطابق روز افتتاح حساب سپرده) مجاز است.", day);

        return new(EligibilityStatus.Allowed, "شرکت مجاز به ثبت درخواست وام در این ماه است.", day);
    }

    /// <summary>آخرین میانگین مثبت در ماه‌های سال جاری قرارداد.</summary>
    public static long? LastAverage(Company company)
    {
        long? last = null;
        foreach (var month in Jalali.ContractMonths(company.ContractDate))
        {
            var row = company.Balances.FirstOrDefault(b => b.Month == month);
            if (row is { Amount: > 0 }) last = row.Amount;
        }
        return last;
    }

    /// <summary>ستون «مانده اعتبار تا این ماه» جدول میانگین‌ها: اعتبار تجمعی تا هر ماه منهای کل تخصیص.</summary>
    public static IReadOnlyDictionary<string, long> RemainingByMonth(SchemeSettings settings, Company company, IReadOnlyList<SchemePlan> plans, long totalAllocated)
    {
        var multiplier = settings.MultiplierFor(company.SalaryFromSepah);
        var share = 1m / Math.Max(1, plans.Count);
        var percentSum = plans.Sum(p => p.UsablePercent / 100m);
        var running = 0L;
        var result = new Dictionary<string, long>();
        foreach (var month in Jalali.ContractMonths(company.ContractDate))
        {
            running += Math.Max(0, company.Balances.FirstOrDefault(b => b.Month == month)?.Amount ?? 0);
            result[month] = Math.Max(0, Round(percentSum * multiplier * running * share) - totalAllocated);
        }
        return result;
    }

    /// <summary>هینت‌های زندهٔ فرم تخصیص (همان updateReqSuggestion نمونه).</summary>
    /// <param name="amounts">در حالت متغیر: مبلغ هر نفر (null = هنوز وارد نشده)</param>
    public static LoanPreview Preview(long remaining, AllocationMode mode, long? amount, IReadOnlyList<long?> amounts)
    {
        var count = amounts.Count;
        var msgs = new List<Hint>();
        LoanPreview Result(long total, bool allowed, int? max = null, long? suggested = null) =>
            new(count, total, remaining, allowed, max, suggested, msgs);
        var available = $"اعتبار قابل استفاده این طرح در این ماه: {PersianText.Rial(remaining)} ({PersianText.TomanWords(remaining)})";

        if (mode == AllocationMode.Variable)
        {
            var sum = amounts.Sum(a => a ?? 0);
            if (count == 0)
            {
                msgs.Add(new(HintLevel.Info, available));
                return Result(0, false);
            }
            if (amounts.Any(a => a is null or 0))
            {
                msgs.Add(new(HintLevel.Info, "برای همه پرسنل انتخاب‌شده، مبلغ وام را در جدول بالا وارد کنید."));
                return Result(sum, false);
            }
            if (sum > remaining)
            {
                msgs.Add(new(HintLevel.Error, $"مجموع مبالغ وارد‌شده ({PersianText.Rial(sum)}) بیشتر از اعتبار باقی‌مانده این طرح ({PersianText.Rial(remaining)}) است."));
                return Result(sum, false);
            }
            msgs.Add(new(HintLevel.Success, $"مجموع مبالغ {PersianText.Number(count)} نفر: {PersianText.Rial(sum)} ({PersianText.TomanWords(sum)}) — مجاز است."));
            return Result(sum, true);
        }

        if (amount is null or 0)
        {
            msgs.Add(new(HintLevel.Info, available));
            return Result(0, false);
        }
        var max = (int)Math.Min(int.MaxValue, remaining / amount.Value);
        var total = amount.Value * count;
        if (count == 0)
        {
            msgs.Add(new(HintLevel.Info, $"با این مبلغ برای هر نفر ({PersianText.TomanWords(amount.Value)})، حداکثر می‌توانید به {PersianText.Number(max)} نفر با این طرح وام بدهید. لطفاً پرسنل را انتخاب کنید."));
            return Result(0, false, max);
        }
        if (total > remaining)
        {
            msgs.Add(new(HintLevel.Error, $"مجموع مبلغ برای {PersianText.Number(count)} نفر انتخاب‌شده ({PersianText.Rial(total)}) بیشتر از اعتبار باقی‌مانده این طرح است. حداکثر تعداد نفراتی که با این مبلغ می‌توان پوشش داد: {PersianText.Number(max)} نفر."));
            return Result(total, false, max, remaining / count);
        }
        msgs.Add(new(HintLevel.Success, $"مجموع مبلغ برای {PersianText.Number(count)} نفر: {PersianText.Rial(total)} ({PersianText.TomanWords(total)}) — مجاز است. با اعتبار باقی‌مانده، حداکثر تا {PersianText.Number(max)} نفر با این مبلغ قابل پوشش است."));
        return Result(total, true, max);
    }

    private static long Round(decimal v) => (long)Math.Round(v, MidpointRounding.AwayFromZero);
}
