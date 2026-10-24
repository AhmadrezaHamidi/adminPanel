namespace FacilityManagement.Tests;

/// <summary>قاعده‌های خالص دامنه برای حذف شرکت، نسخهٔ میانگین‌ها، بازگردانی پرسنل و تاریخ لغو قرارداد.</summary>
public class DomainRulesTests
{
    private static readonly Registrar By = new Registrar(1, "u", null, null, "1");

    private static CompanyEntity NewCompany() =>
        CompanyRules.Create(1, "12345678901", "1",
            new CompanyData("شرکت تست", "NM-1", "12345678", Jalali.ToDate(1404, 1, 5), Jalali.ToDate(1404, 1, 5), false, new[] { 1 }),
            5, By, DateTime.UtcNow, null);

    [Fact]
    public void Company_with_approved_or_open_loans_is_not_deleted()
    {
        var company = NewCompany();
        var approved = Assert.Throws<FacilityDomainException>(() => company.Delete("توضیح حذف", hasApprovedLoans: true, hasOpenLoans: false, DateTime.UtcNow));
        Assert.Equal("شرکتی که درخواست تأییدشده دارد حذف نمی‌شود؛ قرارداد را لغو کنید.", approved.Message);
        var open = Assert.Throws<FacilityDomainException>(() => company.Delete("توضیح حذف", hasApprovedLoans: false, hasOpenLoans: true, DateTime.UtcNow));
        Assert.Equal("این شرکت درخواست وام در جریان تأیید دارد؛ ابتدا آن درخواست‌ها را لغو یا تعیین وضعیت کنید.", open.Message);
        Assert.False(company.IsDeleted);

        var version = company.Version;
        company.Delete("توضیح حذف", hasApprovedLoans: false, hasOpenLoans: false, DateTime.UtcNow);
        Assert.True(company.IsDeleted);
        Assert.Equal(CompanyStatus.Deleted, company.Status);
        Assert.Equal(version + 1, company.Version);
    }

    [Fact]
    public void Balances_version_moves_only_when_a_month_changes()
    {
        var company = NewCompany();
        var today = Jalali.ToDate(1405, 3, 5);
        Assert.Single(company.SetBalances(new (string, long?)[] { ("1405/01", 1_000_000_000) }, By, DateTime.UtcNow, today));
        var version = company.BalancesVersion;

        Assert.Empty(company.SetBalances(new (string, long?)[] { ("1405/01", 1_000_000_000) }, By, DateTime.UtcNow, today));
        Assert.Equal(version, company.BalancesVersion);

        Assert.Single(company.SetBalances(new (string, long?)[] { ("1405/01", 2_000_000_000) }, By, DateTime.UtcNow, today));
        Assert.Equal(version + 1, company.BalancesVersion);
    }

    [Fact]
    public void Personnel_undelete_clears_the_delete_file_and_refuses_the_deleted_status()
    {
        var file = new StoredFileEntity { Id = 7, FileName = "letter.pdf", ContentType = "application/pdf", StorageKey = "k", UploadedBy = "u" };
        var person = new PersonnelEntity
        {
            Status = PersonnelStatus.Deleted, DeleteDescription = "حذف تست", DeleteFile = file, DeleteFileId = file.Id,
            FullName = "علی", NationalCode = "0000000000", Mobile = "09120000000", PersonnelCode = "P1", Registrar = By,
        };

        var bad = Assert.Throws<FacilityDomainException>(() => person.Undelete(PersonnelStatus.Deleted, By, DateTime.UtcNow));
        Assert.Equal("وضعیت بازگردانی نامعتبر است.", bad.Message);
        Assert.Throws<FacilityDomainException>(() => person.Undelete((PersonnelStatus)99, By, DateTime.UtcNow));

        person.Undelete(PersonnelStatus.Approved, By, DateTime.UtcNow);
        Assert.Equal(PersonnelStatus.Approved, person.Status);
        Assert.Null(person.DeleteDescription);
        Assert.Null(person.DeleteFile);
        Assert.Null(person.DeleteFileId);
        Assert.Equal(PersonnelStatus.Deleted, Assert.Single(person.History).From);
    }

    [Fact]
    public void Contract_cancel_date_starts_at_MinCancelDate()
    {
        Assert.Equal(Jalali.ToDate(1405, 1, 1), CompanyRules.MinCancelDate);
        var reason = new ReasonEntity { Id = 1, Type = ReasonType.ContractCancel, Title = "پایان همکاری", IsActive = true };
        var letter = new StoredFileEntity { FileName = "l.pdf", ContentType = "application/pdf", StorageKey = "k", UploadedBy = "u" };
        var today = Jalali.ToDate(1405, 3, 5);

        var company = NewCompany();
        var early = Assert.Throws<FacilityDomainException>(() =>
            company.Cancel(CompanyRules.MinCancelDate.AddDays(-1), reason, "توضیح لغو", letter, By, DateTime.UtcNow, today));
        Assert.Equal("تاریخ لغو باید از ۱۴۰۵/۰۱/۰۱ تا امروز باشد.", early.Message);

        company.Cancel(CompanyRules.MinCancelDate, reason, "توضیح لغو", letter, By, DateTime.UtcNow, today);
        Assert.Equal(CompanyStatus.Cancelled, company.Status);
    }
}
