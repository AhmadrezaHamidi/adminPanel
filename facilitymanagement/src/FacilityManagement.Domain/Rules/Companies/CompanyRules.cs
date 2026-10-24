using System.Text.RegularExpressions;

namespace FacilityManagement.Domain.Rules;

/// <summary>قاعده‌های شرکت (CompanyEntity): ثبت، ویرایش، لغو قرارداد، حذف نرم، میانگین موجودی.</summary>
public static class CompanyRules
{
    public static readonly DateOnly MinContractDate = Jalali.ToDate(1400, 1, 1);
    public static readonly DateOnly MaxContractDate = Jalali.ToDate(1450, 12, 29);
    public static readonly DateOnly MinAccountOpeningDate = Jalali.ToDate(1380, 1, 1);

    /// <summary>اولین تاریخ مجاز لغو قرارداد (US-B6).</summary>
    public static readonly DateOnly MinCancelDate = Jalali.ToDate(1405, 1, 1);

    public static CompanyEntity Create(int schemeId, string nationalId, string branchCode, CompanyData data, int maxPlans,
        Registrar by, DateTime now, StoredFileEntity? agreementFile)
    {
        if (!Regex.IsMatch(nationalId ?? "", @"^\d{11}$")) throw new FacilityDomainException("شناسهٔ ملی شرکت باید ۱۱ رقم باشد.");
        if (string.IsNullOrWhiteSpace(branchCode)) throw new FacilityDomainException("کد شعبهٔ شرکت مشخص نیست.");
        var company = new CompanyEntity
        {
            SchemeId = schemeId,
            NationalId = nationalId!,
            BranchCode = branchCode.Trim(),
            Status = CompanyStatus.Active,
            Registrar = by,
            CreatedAt = now,
            AgreementFile = agreementFile,
        };
        Apply(company, data, maxPlans);
        return company;
    }

    public static void Update(this CompanyEntity company, CompanyData data, int maxPlans, StoredFileEntity? newAgreementFile)
    {
        EnsureNotDeleted(company);
        Apply(company, data, maxPlans);
        if (newAgreementFile != null) company.AgreementFile = newAgreementFile;
        company.Bump();
    }

    /// <summary>US-B6: لغو قرارداد. تاریخ از ۱۴۰۵/۰۱/۰۱ تا امروز؛ دلیل، توضیح و فایل نامه الزامی.</summary>
    public static void Cancel(this CompanyEntity company, DateOnly cancelDate, ReasonEntity reason, string description,
        StoredFileEntity letterFile, Registrar by, DateTime now, DateOnly today)
    {
        EnsureNotDeleted(company);
        if (company.Status != CompanyStatus.Active) throw new FacilityDomainException("قرارداد این شرکت فعال نیست.");
        if (reason.Type != ReasonType.ContractCancel || !reason.IsActive) throw new FacilityDomainException("انتخاب دلیل لغو الزامی است.");
        if (cancelDate < MinCancelDate || cancelDate > today) throw new FacilityDomainException("تاریخ لغو باید از ۱۴۰۵/۰۱/۰۱ تا امروز باشد.");
        description = (description ?? "").Trim();
        if (description.Length is < 5 or > 1000) throw new FacilityDomainException("درج دلیل (۵ تا ۱۰۰۰ حرف) الزامی است.");
        company.Status = CompanyStatus.Cancelled;
        company.Cancellation = new CompanyCancellationEntity
        {
            CancelDate = cancelDate,
            ReasonId = reason.Id,
            ReasonTitle = reason.Title,
            Description = description,
            LetterFile = letterFile,
            CancelledBy = by,
            CancelledAt = now,
        };
        company.Bump();
    }

    /// <summary>
    /// حذف نرم؛ در داشبورد «شرکت‌های حذف‌شده» می‌ماند. شرکتی که درخواست تأییدشده یا در جریان تأیید دارد حذف نمی‌شود
    /// (Handler از Repository می‌پرسد و نتیجه را می‌دهد، مثل isLocked در PersonnelRules.Delete).
    /// </summary>
    public static void Delete(this CompanyEntity company, string description, bool hasApprovedLoans, bool hasOpenLoans, DateTime now)
    {
        EnsureNotDeleted(company);
        if (hasApprovedLoans) throw new FacilityDomainException("شرکتی که درخواست تأییدشده دارد حذف نمی‌شود؛ قرارداد را لغو کنید.");
        if (hasOpenLoans)
            throw new FacilityDomainException("این شرکت درخواست وام در جریان تأیید دارد؛ ابتدا آن درخواست‌ها را لغو یا تعیین وضعیت کنید.");
        description = (description ?? "").Trim();
        if (description.Length is < 5 or > 500) throw new FacilityDomainException("توضیح حذف: ۵ تا ۵۰۰ حرف.");
        company.DeletedAt = now;
        company.DeleteDescription = description;
        company.Status = CompanyStatus.Deleted;
        company.Bump();
    }

    /// <summary>بازگردانی حذف از گزارش تغییرات (Q16): شرکت با وضعیت قبل از حذف برمی‌گردد.</summary>
    public static void Undelete(this CompanyEntity company, CompanyStatus status)
    {
        if (!company.IsDeleted) throw new FacilityDomainException("این شرکت حذف‌شده نیست.");
        if (status == CompanyStatus.Deleted || !Enum.IsDefined(status)) status = CompanyStatus.Active;
        company.DeletedAt = null;
        company.DeleteDescription = null;
        company.Status = status;
        company.Bump();
    }

    /// <summary>US-B4: ثبت میانگین موجودی ماه‌های سال جاری قرارداد (در تاریخ today). null یعنی خالی کردن ماه.</summary>
    /// <returns>ماه‌هایی که واقعاً عوض شدند با مقدار قبلی و جدید (برای گزارش تغییرات).</returns>
    public static IReadOnlyList<(string Month, long? Before, long? After)> SetBalances(this CompanyEntity company,
        IReadOnlyList<(string Month, long? Amount)> months, Registrar by, DateTime now, DateOnly today)
    {
        EnsureNotDeleted(company);
        var valid = Jalali.ContractMonths(company.ContractDate, today);
        foreach (var (month, amount) in months)
        {
            if (!valid.Contains(month)) throw new FacilityDomainException($"ماه {PersianText.Digits(month)} در سال جاری قرارداد نیست.");
            if (amount is < 1 or > 999_999_999_999_999) throw new FacilityDomainException("میانگین موجودی باید بین ۱ ریال و ۱۵ رقم باشد.");
        }
        var changes = new List<(string Month, long? Before, long? After)>();
        foreach (var (month, amount) in months)
        {
            var row = company.Balances.FirstOrDefault(b => b.Month == month);
            var before = row?.Amount;
            if (before == amount) continue;
            if (amount == null) company.Balances.Remove(row!);
            else if (row == null) company.Balances.Add(NewBalance(month, amount.Value, by, now));
            else SetAmount(row, amount.Value, by, now);
            changes.Add((month, before, amount));
        }
        // ذخیرهٔ بی‌تغییر نسخه را بالا نمی‌برد تا کاربر دیگری که هم‌زمان جدول را باز کرده بی‌دلیل خطای هم‌زمانی نگیرد.
        if (changes.Count > 0) company.BalancesVersion++;
        return changes;
    }

    /// <summary>بازگردانی میانگین‌ها از گزارش تغییرات.</summary>
    public static void RestoreBalances(this CompanyEntity company, IReadOnlyDictionary<string, long> snapshot, Registrar by, DateTime now)
    {
        foreach (var gone in company.Balances.Where(b => !snapshot.ContainsKey(b.Month)).ToList())
            company.Balances.Remove(gone);
        foreach (var pair in snapshot)
        {
            var row = company.Balances.FirstOrDefault(b => b.Month == pair.Key);
            if (row == null) company.Balances.Add(NewBalance(pair.Key, pair.Value, by, now));
            else if (row.Amount != pair.Value) SetAmount(row, pair.Value, by, now);
        }
        company.BalancesVersion++;
    }

    public static void EnsureBalancesVersion(this CompanyEntity company, string? rowVersion)
    {
        if (rowVersion != company.BalancesVersion.ToString())
            throw FacilityDomainException.Conflict("میانگین‌ها هم‌زمان توسط کاربر دیگری تغییر کرده است.");
    }

    /// <summary>
    /// تخصیص اعتبار: نسخهٔ شرکت بالا می‌رود تا دو ثبت هم‌زمان روی یک شرکت با هم از اعتبار طرح بیشتر برندارند
    /// (دومی هنگام ذخیره Conflict می‌گیرد و با اعتبار تازه دوباره بررسی می‌شود).
    /// </summary>
    public static void ReserveCredit(this CompanyEntity company) => company.Bump();

    public static IReadOnlyDictionary<string, long> BalanceSnapshot(this CompanyEntity company) =>
        company.Balances.ToDictionary(b => b.Month, b => b.Amount);

    private static void Apply(CompanyEntity company, CompanyData d, int maxPlans)
    {
        var name = (d.Name ?? "").Trim();
        if (!Regex.IsMatch(name, @"^[؀-ۿ‌\s0-9۰-۹]{3,100}$")) throw new FacilityDomainException("نام شرکت: ۳ تا ۱۰۰ حرف فارسی، فاصله و عدد.");
        if (!Regex.IsMatch(d.AgreementNumber ?? "", @"^[\p{L}0-9/\-.]{3,50}$")) throw new FacilityDomainException("شمارهٔ تفاهم‌نامه: ۳ تا ۵۰ حرف، عدد، / - .");
        if (!Regex.IsMatch(d.AccountNumber ?? "", @"^\d{8,24}$")) throw new FacilityDomainException("شمارهٔ حساب باید ۸ تا ۲۴ رقم باشد.");
        if (d.ContractDate < MinContractDate || d.ContractDate > MaxContractDate) throw new FacilityDomainException("تاریخ انعقاد قرارداد باید بین ۱۴۰۰/۰۱/۰۱ و ۱۴۵۰/۱۲/۲۹ باشد.");
        if (d.AccountOpeningDate < MinAccountOpeningDate || d.AccountOpeningDate > MaxContractDate)
            throw new FacilityDomainException("تاریخ افتتاح حساب سپرده باید بین ۱۳۸۰/۰۱/۰۱ و ۱۴۵۰/۱۲/۲۹ باشد.");
        var planIds = (d.PlanIds ?? Array.Empty<int>()).Distinct().ToList();
        if (planIds.Count == 0) throw new FacilityDomainException("حداقل یک طرح باید انتخاب شود.");
        if (planIds.Count > maxPlans) throw new FacilityDomainException($"حداکثر {PersianText.Number(maxPlans)} طرح قابل انتخاب است.");

        company.Name = name;
        company.AgreementNumber = d.AgreementNumber!;
        company.AccountNumber = d.AccountNumber!;
        company.ContractDate = d.ContractDate;
        company.AccountOpeningDate = d.AccountOpeningDate;
        company.SalaryFromSepah = d.SalaryFromSepah;
        foreach (var removed in company.Plans.Where(p => !planIds.Contains(p.PlanId)).ToList())
            company.Plans.Remove(removed);
        foreach (var id in planIds.Where(id => company.Plans.All(p => p.PlanId != id)))
            company.Plans.Add(new CompanyPlanEntity { PlanId = id });
    }

    private static MonthlyBalanceEntity NewBalance(string month, long amount, Registrar by, DateTime at) =>
        new MonthlyBalanceEntity { Month = month, Amount = amount, EditedBy = by, EditedAt = at };

    private static void SetAmount(MonthlyBalanceEntity row, long amount, Registrar by, DateTime at)
    {
        row.Amount = amount;
        row.EditedBy = by;
        row.EditedAt = at;
    }

    private static void EnsureNotDeleted(CompanyEntity company)
    {
        if (company.IsDeleted) throw FacilityDomainException.NotFound("شرکت یافت نشد.");
    }
}
