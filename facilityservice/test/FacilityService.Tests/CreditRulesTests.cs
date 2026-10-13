namespace FacilityService.Tests;

/// <summary>قواعد خالص دامنه: تاریخ شمسی، عدد به حروف، بنر واجد شرایط بودن.</summary>
public class CreditRulesTests
{
    [Fact]
    public void Jalali_helpers_match_frontend()
    {
        Assert.Equal((1405, 7, 20), Jalali.Of(new DateOnly(2026, 10, 12)));
        Assert.Equal("1405/07", Jalali.MonthKey(new DateOnly(2026, 10, 12)));
        Assert.Equal(new DateOnly(2026, 7, 11), Jalali.AddMonths(new DateOnly(2026, 10, 12), -3));
        Assert.Equal(new DateOnly(2025, 3, 21), Jalali.ToDate(1404, 1, 1));
        Assert.Equal(["1405/11", "1405/12", "1406/01"], Jalali.ContractMonths(Jalali.ToDate(1405, 11, 5)).Take(3));
        Assert.Equal(2, Jalali.WholeMonthsBetween(Jalali.ToDate(1405, 4, 20), Jalali.ToDate(1405, 7, 19)));
    }

    [Fact]
    public void Persian_words_and_money_text_match_prototype()
    {
        Assert.Equal("یک میلیون و دویست و پنجاه هزار", PersianText.Words(1_250_000));
        Assert.Equal("صفر", PersianText.Words(0));
        Assert.Equal("۱۲,۳۴۵ ریال (۱,۲۳۵ تومان)", PersianText.Rial(12_345));
        Assert.Equal("پنج میلیون تومان", PersianText.TomanWords(50_000_000));
    }

    private static Company NewCompany(DateOnly contract, DateOnly opening)
    {
        var r = new Registrar(1, "u", null, null, "1");
        return Company.Create(1, "12345678901", "1", new CompanyData("شرکت تست", "NM-1", "12345678", contract, opening, false, [1]), 5, r, DateTime.UtcNow, null);
    }

    private static SchemeSettings Settings(int delay = 1)
    {
        var s = new SchemeSettings(1);
        s.Update(null, null, null, null, null, null, 12, 4, null, delay, null, null, null);
        return s;
    }

    [Fact]
    public void Banner_checks_introduction_delay_transfer_day_and_expiry()
    {
        var today = new DateOnly(2026, 10, 12); // ۱۴۰۵/۰۷/۲۰
        var company = NewCompany(Jalali.ToDate(1405, 7, 1), Jalali.ToDate(1405, 7, 20));
        Assert.Equal(EligibilityStatus.IntroductionNotYetAllowed, CreditRules.Banner(Settings(), company, today).Status);
        Assert.Equal(EligibilityStatus.Allowed, CreditRules.Banner(Settings(delay: 0), company, today).Status);

        var otherDay = NewCompany(Jalali.ToDate(1405, 1, 1), Jalali.ToDate(1405, 1, 3));
        var banner = CreditRules.Banner(Settings(), otherDay, today);
        Assert.Equal(EligibilityStatus.NotTransferDay, banner.Status);
        Assert.Equal(3, banner.AllowedDayOfMonth);

        // ۱۲ ماه قرارداد + ۴ ماه مهلت ← بعد از آن غیرفعال
        var old = NewCompany(Jalali.ToDate(1404, 2, 20), Jalali.ToDate(1404, 2, 20));
        Assert.Equal(EligibilityStatus.ContractInactive, CreditRules.Banner(Settings(), old, today).Status);
    }

    [Fact]
    public void Loan_status_transitions_follow_stages()
    {
        var by = new Registrar(1, "u", null, null, "1");
        var batch = new LoanBatch(1, "1", 1, AllocationMode.Single, new DateOnly(2026, 10, 12), null, by, DateTime.UtcNow);
        var r = batch.Add(1, 20_000_000, 1, by, DateTime.UtcNow);
        Assert.False(r.TryDecide(ApprovalStage.Credit, true, false, null, null, by, DateTime.UtcNow));
        Assert.True(r.TryDecide(ApprovalStage.Manager, true, false, null, null, by, DateTime.UtcNow));
        Assert.True(r.TryDecide(ApprovalStage.Credit, true, true, null, null, by, DateTime.UtcNow));
        Assert.Equal(LoanRequestStatus.PendingDigital, r.Status);
        Assert.Throws<FacilityDomainException>(() => r.RemoveFromBatch(by, DateTime.UtcNow));
        Assert.Throws<FacilityDomainException>(() => batch.Add(2, 5_000_000, 1, by, DateTime.UtcNow));
    }
}
