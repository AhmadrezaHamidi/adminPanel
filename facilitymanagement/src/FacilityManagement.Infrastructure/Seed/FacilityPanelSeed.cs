namespace FacilityManagement.Infrastructure.Seed;

/// <summary>
/// دادهٔ اولیه: طرح «نگین میثاق» با تنظیمات و جدول درصد قابل استفادهٔ نمونهٔ پنل و فهرست‌های داینامیک.
/// همان دادهٔ Migration «SeedNeginMisaghScheme»؛ برای تکمیل دادهٔ نمونه (روی SQL Server خود Migration این را می‌سازد).
/// </summary>
public static class FacilityPanelSeed
{
    public static readonly decimal[] MurabahaRates = { 5, 10, 15, 20, 23 };

    /// <summary>ترتیب نمونهٔ پنل (buildPlanMatrix): قرض‌الحسنه، سپس برای هر نرخ مرابحه همهٔ مدت‌ها.</summary>
    public static IReadOnlyList<UsablePercentRow> UsableTable { get; } = BuildUsableTable();

    public static readonly (ReasonType Type, string[] Titles)[] Reasons =
    {
        (ReasonType.ContractCancel, new[] { "عدم تمدید به درخواست شرکت", "لغو قرارداد توسط مدیریت شعب منطقه" }),
        (ReasonType.LoanReject, new[] { "عدم کنترل سقف فردی", "پایین بودن رتبه اعتباری" }),
        (ReasonType.RemoteGrantDenied, new[] { "رتبه اعتباری غیرمجاز", "عدم کفایت سقف تسهیلات بر اساس اعتبارسنجی" }),
        (ReasonType.LoanCancel, new[] { "انصراف متقاضی", "ترک خدمت" }),
        (ReasonType.PersonnelReject, new[] { "اطلاعات نادرست", "عدم احراز شرایط" }),
        (ReasonType.DocumentType, new[] { "تصویر بنکو", "نامه", "گردش حساب" }),
    };

    public static async Task EnsureSeedAsync(FacilityDBContext db, CancellationToken ct = default)
    {
        if (await db.Schemes.AnyAsync(ct)) return;
        var scheme = SchemeRules.Create("NEGIN", "نگین میثاق");
        db.Schemes.Add(scheme);
        await db.SaveChangesAsync(ct);

        var settings = SchemeSettingsRules.Create(scheme.Id);
        settings.Update(new[] { ContractType.QardHasan, ContractType.Murabaha }, 4, MurabahaRates, new[] { 12, 24, 36, 48, 60 }, 1.1m, 1m,
            contractDurationMonths: 12, graceMonths: 4, maxPlans: 5, introductionDelayMonths: 1, waitingPeriodDays: 0,
            usableTable: UsableTable);
        db.SchemeSettings.Add(settings);

        foreach (var (type, titles) in Reasons)
            for (var i = 0; i < titles.Length; i++)
                db.Reasons.Add(ReasonRules.Create(scheme.Id, type, titles[i], i));
        await db.SaveChangesAsync(ct);
    }

    private static IReadOnlyList<UsablePercentRow> BuildUsableTable()
    {
        var rows = new List<UsablePercentRow>();
        foreach (var (term, usable) in new[] { (12, 8m), (24, 6m), (36, 5m), (48, 4m), (60, 3m) })
            rows.Add(new UsablePercentRow(term, ContractType.QardHasan, 4, usable));

        var murabaha = new (int Term, decimal[] Usable)[]
        {
            (12, new decimal[] { 10, 15, 25, 35, 45 }),
            (24, new decimal[] { 8, 10, 15, 20, 25 }),
            (36, new decimal[] { 6, 8, 10, 15, 20 }),
            (48, new decimal[] { 4, 6, 8, 10, 15 }),
            (60, new decimal[] { 3, 5, 6, 8, 10 }),
        };
        for (var i = 0; i < MurabahaRates.Length; i++)
            foreach (var (term, usable) in murabaha)
                rows.Add(new UsablePercentRow(term, ContractType.Murabaha, MurabahaRates[i], usable[i]));
        return rows;
    }
}
