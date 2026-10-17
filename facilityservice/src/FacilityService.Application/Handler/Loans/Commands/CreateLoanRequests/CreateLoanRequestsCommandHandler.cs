using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using FacilityService.Contracts.Common;
using FacilityService.Contracts.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.Handler.Loans.Commands.CreateLoanRequests;

public sealed class CreateLoanRequestsCommandHandler(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time)
    : LoanHandlerBase(db, user, time), IRequestHandler<CreateLoanRequestsCommand, FacilityBaseMessageResponse<LoanBatchDto>>
{
    public const string ReplayMessage = "این درخواست قبلاً ثبت شده بود؛ همان نتیجه برگردانده شد.";
    public const string KeyReusedMessage = "این Idempotency-Key قبلاً برای درخواست دیگری استفاده شده است؛ برای درخواست جدید کلید تازه بفرستید.";
    public const string KeyInvalidMessage = "Idempotency-Key باید ۱ تا ۱۰۰ نویسه از حروف انگلیسی، عدد و _ . : - باشد.";

    private static readonly Regex KeyFormat = new(@"^[A-Za-z0-9_.:\-]{1,100}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public async Task<FacilityBaseMessageResponse<LoanBatchDto>> Handle(CreateLoanRequestsCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.LoansCreate);

        // Idempotency-Key: بعد از چک دامنه (تا وجود ثبت برای کاربر خارج از دامنه لو نرود) و قبل از اعتبارسنجی‌های وابسته به زمان و اعتبار،
        // چون بعد از ثبت اول، «درخواست باز» و مانده اعتبار همان درخواست را رد می‌کردند.
        string? scopedKey = null, hash = null;
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var key = request.IdempotencyKey.Trim();
            if (!KeyFormat.IsMatch(key)) throw Invalid(KeyInvalidMessage);
            scopedKey = $"{Me.PanelUserId}:{key}";   // کلید هر کاربر جدا است؛ کاربر دیگر نتیجهٔ او را نمی‌گیرد
            hash = Fingerprint(request, company.Id);
            var existing = await FindByKeyAsync(company.Id, scopedKey, ct);
            if (existing != null) return await ReplayAsync(existing, hash, ct);
        }

        // قاعدهٔ ۹: تاریخ مبنا فقط در بازهٔ یک ماه گذشته
        if (request.BaseDate > Today || request.BaseDate < Jalali.AddMonths(Today, -1))
            throw Invalid("تاریخ مبنا فقط در بازهٔ یک ماه گذشته مجاز است.");
        var credit = await CreditAsync(company, request.BaseDate, ct);
        if (credit.Banner.Status != EligibilityStatus.Allowed) throw Invalid(credit.Banner.Message);
        var plan = credit.Plans.FirstOrDefault(p => p.Plan.Id == request.PlanId) ?? throw Invalid("ابتدا یکی از طرح‌های تفاهم‌نامه را انتخاب کنید.");

        if (request.Items.Count == 0) throw Invalid("حداقل یک نفر انتخاب کنید.");
        if (request.Items.Select(i => i.PersonnelId).Distinct().Count() != request.Items.Count) throw Invalid("هر نفر فقط یک بار قابل انتخاب است.");
        var amounts = request.Items.Select(i => request.Mode == AllocationMode.Single ? request.Amount ?? 0 : i.Amount ?? 0).ToList();
        if (amounts.Any(a => a <= 0)) throw Invalid("مبلغ وام برای همهٔ افراد انتخاب‌شده الزامی است.");
        var total = amounts.Sum();
        if (total > plan.RemainingThisMonth)
            throw Invalid($"مجموع مبالغ ({PersianText.Rial(total)}) بیشتر از اعتبار باقی‌ماندهٔ این طرح ({PersianText.Rial(plan.RemainingThisMonth)}) است.");

        var people = await EligiblePersonnelAsync(company.Id, request.Items.Select(i => i.PersonnelId).ToList(), ct);
        var batch = new LoanBatch(company.Id, company.BranchCode, plan.Plan.Id, request.Mode, request.BaseDate, request.Description, Me, Now);
        for (var i = 0; i < request.Items.Count; i++)
        {
            var person = people[request.Items[i].PersonnelId];
            batch.Add(person.Id, amounts[i], request.Items[i].PaymentOrder ?? person.Priority, Me, Now);
        }
        if (scopedKey != null) batch.UseIdempotency(scopedKey, hash!);
        Db.LoanBatches.Add(batch);
        Log(ChangeLogCategory.Loan, "ثبت درخواست وام",
            $"{company.Name}: {PersianText.Number(request.Items.Count)} نفر، {plan.Plan.Title}، مجموع {PersianText.Rial(total)}", company,
            after: new { plan = plan.Plan.Id, total, people = request.Items.Count });
        try
        {
            await Db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (scopedKey != null)
        {
            // دو درخواست هم‌زمان با یک کلید: ایندکس یکتا یکی را رد کرده؛ برندهٔ ثبت‌شده را برگردان (اگر دلیل دیگری بود، خطا همان است).
            var winner = await FindByKeyAsync(company.Id, scopedKey, ct);
            if (winner == null) throw;
            return await ReplayAsync(winner, hash!, ct);
        }
        return Ok(await BatchDtoAsync(batch, ct));
    }

    private Task<LoanBatch?> FindByKeyAsync(long companyId, string scopedKey, CancellationToken ct) =>
        Db.LoanBatches.AsNoTracking().Include(b => b.Requests)
            .FirstOrDefaultAsync(b => b.CompanyId == companyId && b.IdempotencyKey == scopedKey, ct);

    /// <summary>همان محتوا ← نتیجهٔ ثبت اول (وضعیت فعلی درخواست‌ها)؛ محتوای دیگر با همان کلید ← 409.</summary>
    private async Task<FacilityBaseMessageResponse<LoanBatchDto>> ReplayAsync(LoanBatch existing, string hash, CancellationToken ct)
    {
        if (!string.Equals(existing.IdempotencyHash, hash, StringComparison.Ordinal))
            throw FacilityDomainException.Conflict(KeyReusedMessage);
        return Ok(await BatchDtoAsync(existing, ct), ReplayMessage);
    }

    /// <summary>
    /// اثر انگشت محتوای معنادار درخواست. فیلدی که در حالت انتخاب‌شده اثری ندارد (مبلغ کلی در حالت جدا، مبلغ هر نفر در حالت یکسان)
    /// وارد نمی‌شود تا ارسال دوبارهٔ معادل، «محتوای دیگر» حساب نشود. ترتیب افراد حفظ می‌شود.
    /// </summary>
    private static string Fingerprint(CreateLoanRequestsCommand r, long companyId)
    {
        var single = r.Mode == AllocationMode.Single;
        var canonical = ToJson(new
        {
            companyId,
            r.PlanId,
            baseDate = r.BaseDate.ToString("yyyy-MM-dd"),
            mode = (int)r.Mode,
            amount = single ? r.Amount : null,
            description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim(),
            items = r.Items.Select(i => new { i.PersonnelId, amount = single ? null : i.Amount, i.PaymentOrder }),
        })!;
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}
