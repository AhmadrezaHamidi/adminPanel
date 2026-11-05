namespace FacilityManagement.Domain.Rules;

/// <summary>قاعده‌های اطلاعات پایهٔ طرح (SchemeSettingsEntity، US-A2).</summary>
public static class SchemeSettingsRules
{
    public static SchemeSettingsEntity Create(int schemeId) => new SchemeSettingsEntity { SchemeId = schemeId };

    /// <summary>ذخیرهٔ تنظیمات. مقدار null یعنی «تغییر نکند» (پر کردن همهٔ موارد الزامی نیست).</summary>
    public static void Update(this SchemeSettingsEntity settings,
        IReadOnlyList<ContractType>? contractTypes, decimal? qardHasanRate, IReadOnlyList<decimal>? murabahaRates,
        IReadOnlyList<int>? repaymentTerms, decimal? multiplierYes, decimal? multiplierNo, int? contractDurationMonths,
        int? graceMonths, int? maxPlans, int? introductionDelayMonths, int? waitingPeriodDays,
        IReadOnlyList<UsablePercentRow>? usableTable)
    {
        if (contractTypes != null)
        {
            if (contractTypes.Count is < 1 or > 2 || contractTypes.Distinct().Count() != contractTypes.Count || contractTypes.Any(t => !Enum.IsDefined(t)))
                throw new FacilityDomainException("نوع عقد: حداقل یک و حداکثر دو مورد (قرض‌الحسنه، مرابحه).");
            settings.ContractTypes = contractTypes.ToList();
        }
        if (qardHasanRate != null)
        {
            if (qardHasanRate is < 0 or > 4) throw new FacilityDomainException("نرخ قرض‌الحسنه باید بین ۰ تا ۴ درصد باشد.");
            settings.QardHasanRate = qardHasanRate.Value;
            // مثل نمونهٔ پنل: نرخ همهٔ طرح‌های قرض‌الحسنه همین یک نرخ است
            foreach (var plan in settings.Plans.Where(p => p.ContractType == ContractType.QardHasan)) plan.ChangeRate(settings.QardHasanRate);
        }
        if (murabahaRates != null)
        {
            if (murabahaRates.Count > 5 || murabahaRates.Any(r => r is < 0 or > 23))
                throw new FacilityDomainException("نرخ‌های مرابحه: حداکثر ۵ نرخ، هرکدام ۰ تا ۲۳ درصد.");
            settings.MurabahaRates = murabahaRates.Distinct().OrderBy(r => r).ToList();
        }
        if (repaymentTerms != null)
        {
            if (repaymentTerms.Any(t => t % 3 != 0 || t is < 3 or > 60))
                throw new FacilityDomainException("مدت‌های بازپرداخت باید مضرب ۳ و بین ۳ تا ۶۰ ماه باشد.");
            settings.RepaymentTermsMonths = repaymentTerms.Distinct().OrderBy(t => t).ToList();
        }
        if (multiplierYes != null) settings.SalaryFromSepahMultiplierYes = Multiplier(multiplierYes.Value);
        if (multiplierNo != null) settings.SalaryFromSepahMultiplierNo = Multiplier(multiplierNo.Value);
        if (contractDurationMonths != null) settings.ContractDurationMonths = Range(contractDurationMonths.Value, 1, 120, "مدت قرارداد: ۱ تا ۱۲۰ ماه.");
        if (graceMonths != null) settings.GraceMonthsAfterExpiry = Range(graceMonths.Value, 0, 120, "مهلت استفاده پس از انقضا: ۰ تا ۱۲۰ ماه.");
        if (maxPlans != null) settings.MaxPlansPerCompany = Range(maxPlans.Value, 1, 10, "حداکثر تعداد طرح: ۱ تا ۱۰.");
        if (introductionDelayMonths != null) settings.PersonnelIntroductionDelayMonths = Range(introductionDelayMonths.Value, 0, 120, "مهلت معرفی پرسنل: ۰ تا ۱۲۰ ماه.");
        if (waitingPeriodDays != null) settings.WaitingPeriodDays = Range(waitingPeriodDays.Value, 0, 180, "دورهٔ انتظار: ۰ تا ۱۸۰ روز.");
        if (usableTable != null) ReplacePlans(settings, usableTable);
        settings.Bump();
    }

    /// <summary>ضریب حقوق مطابق «دریافت حقوق از سپه» شرکت.</summary>
    public static decimal MultiplierFor(this SchemeSettingsEntity settings, bool salaryFromSepah) =>
        salaryFromSepah ? settings.SalaryFromSepahMultiplierYes : settings.SalaryFromSepahMultiplierNo;

    /// <summary>
    /// طرح‌ها با (نوع عقد، نرخ، مدت) شناخته می‌شوند تا Id طرح‌هایی که شرکت‌ها و درخواست‌ها دارند ثابت بماند.
    /// ردیف حذف‌شده غیرفعال می‌شود، نه پاک.
    /// </summary>
    private static void ReplacePlans(SchemeSettingsEntity settings, IReadOnlyList<UsablePercentRow> rows)
    {
        foreach (var r in rows)
        {
            if (r.UsablePercent is < 0.1m or > 100) throw new FacilityDomainException("درصد قابل استفاده باید بین ۰٫۱ تا ۱۰۰ باشد.");
            if (r.TermMonths % 3 != 0 || r.TermMonths is < 3 or > 60) throw new FacilityDomainException("مدت طرح باید مضرب ۳ و بین ۳ تا ۶۰ ماه باشد.");
            if (r.Rate is < 0 or > 23) throw new FacilityDomainException("نرخ طرح باید بین ۰ تا ۲۳ درصد باشد.");
        }
        // ردیف قرض‌الحسنه نرخ جدا ندارد؛ همیشه نرخ ثابت اطلاعات پایه (نمونهٔ پنل: usable[term].qarz)
        var qardHasanRate = settings.QardHasanRate;
        rows = rows.Select(r => r.ContractType == ContractType.QardHasan ? r with { Rate = qardHasanRate } : r).ToList();
        if (rows.GroupBy(r => (r.ContractType, r.Rate, r.TermMonths)).Any(g => g.Count() > 1))
            throw new FacilityDomainException("در جدول درصد قابل استفاده ردیف تکراری وجود دارد.");

        foreach (var plan in settings.Plans) plan.Deactivate();
        foreach (var r in rows)
        {
            var plan = settings.Plans.FirstOrDefault(p => p.Matches(r.ContractType, r.Rate, r.TermMonths));
            if (plan == null) settings.Plans.Add(SchemePlanRules.Create(settings.SchemeId, r.ContractType, r.Rate, r.TermMonths, r.UsablePercent));
            else plan.Activate(r.UsablePercent);
        }
    }

    private static decimal Multiplier(decimal v) =>
        v is >= 0.01m and <= 10 ? Math.Round(v, 2) : throw new FacilityDomainException("ضریب حقوق باید بین ۰٫۰۱ تا ۱۰ باشد.");

    private static int Range(int v, int min, int max, string message) =>
        v >= min && v <= max ? v : throw new FacilityDomainException(message);
}
