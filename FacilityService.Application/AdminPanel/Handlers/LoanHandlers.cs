using FacilityService.Application.AdminPanel.Contracts;
using FacilityService.Application.AdminPanel.Contracts.Loans;
using FacilityService.Application.AdminPanel.Data;
using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.AdminPanel.Handlers;

/// <summary>تب «تخصیص وام» — US-E4، E5، D2..D6.</summary>
public sealed class LoanHandlers(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time)
    : FacilityPanelHandlerBase(db, user, time),
      IRequestHandler<GetCompanyCreditQuery, FacilityBaseMessageResponse<CompanyCreditDto>>,
      IRequestHandler<PreviewLoanRequestQuery, FacilityBaseMessageResponse<LoanRequestPreviewDto>>,
      IRequestHandler<CreateLoanRequestsCommand, FacilityBaseMessageResponse<LoanBatchDto>>,
      IRequestHandler<SearchLoanRequestsQuery, FacilityBaseMessageResponse<FacilityPagedResponse<LoanRequestListItemDto>>>,
      IRequestHandler<GetLoanRequestQuery, FacilityBaseMessageResponse<LoanRequestDetailsDto>>,
      IRequestHandler<AddLoanBatchMemberCommand, FacilityBaseMessageResponse<LoanBatchDto>>,
      IRequestHandler<RemoveLoanBatchMemberCommand, FacilityBaseMessageResponse<LoanBatchDto>>,
      IRequestHandler<CancelLoanRequestCommand, FacilityBaseMessageResponse<LoanRequestListItemDto>>
{
    public async Task<FacilityBaseMessageResponse<CompanyCreditDto>> Handle(GetCompanyCreditQuery request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.LoansCreditView);
        var credit = await CreditAsync(company, request.BaseDate ?? Today, ct);
        return Ok(new CompanyCreditDto(company.Id, credit.BaseDate,
            new EligibilityBannerDto(credit.Banner.Status, credit.Banner.Message, credit.Banner.AllowedDayOfMonth),
            credit.MonthRemainingCredit, credit.TotalAverageBase, credit.CurrentMonthAverage,
            credit.Plans.Select(p => new PlanCreditDto(p.Plan.Id, p.Plan.Title, p.Plan.ContractTitle, p.Plan.Rate, p.Plan.TermMonths,
                p.ShareOfAverage, p.Plan.UsablePercent, p.CreatedCredit, p.Allocated, p.RemainingThisMonth)).ToList()));
    }

    public async Task<FacilityBaseMessageResponse<LoanRequestPreviewDto>> Handle(PreviewLoanRequestQuery request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.LoansCreate);
        var credit = await CreditAsync(company, request.BaseDate ?? Today, ct);
        var plan = credit.Plans.FirstOrDefault(p => p.Plan.Id == request.PlanId) ?? throw Invalid("طرح انتخاب‌شده در تفاهم‌نامهٔ این شرکت نیست.");
        var preview = CreditRules.Preview(plan.RemainingThisMonth, request.Mode, request.Amount, request.Items.Select(i => i.Amount).ToList());
        return Ok(new LoanRequestPreviewDto(preview.SelectedCount, preview.Total, preview.RemainingCredit, preview.IsAllowed,
            preview.MaxCoverablePeople, preview.SuggestedMaxAmount, preview.Messages.Select(m => new HintDto(m.Level, m.Text)).ToList()));
    }

    public async Task<FacilityBaseMessageResponse<LoanBatchDto>> Handle(CreateLoanRequestsCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.LoansCreate);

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
        Db.LoanBatches.Add(batch);
        Log(ChangeLogCategory.Loan, "ثبت درخواست وام",
            $"{company.Name}: {PersianText.Number(request.Items.Count)} نفر، {plan.Plan.Title}، مجموع {PersianText.Rial(total)}", company,
            after: new { plan = plan.Plan.Id, total, people = request.Items.Count });
        await Db.SaveChangesAsync(ct);
        return Ok(await BatchDtoAsync(batch, ct));
    }

    public async Task<FacilityBaseMessageResponse<FacilityPagedResponse<LoanRequestListItemDto>>> Handle(SearchLoanRequestsQuery request, CancellationToken ct)
    {
        var query = ScopedLoans(K.LoansView);
        if (request.CompanyId != null) query = query.Where(l => l.CompanyId == request.CompanyId);
        if (!string.IsNullOrWhiteSpace(request.BranchCode)) query = query.Where(l => l.BranchCode == request.BranchCode);
        if (request.Status != null) query = query.Where(l => l.Status == request.Status);
        if (request.PlanId != null) query = query.Where(l => l.PlanId == request.PlanId);
        if (request.From is { } from) query = query.Where(l => l.CreatedAt >= from.ToDateTime(TimeOnly.MinValue));
        if (request.To is { } to) query = query.Where(l => l.CreatedAt < to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        var term = request.Term?.Trim();
        if (!string.IsNullOrEmpty(term))
            query = query.Where(l => Db.Personnel.Any(p => p.Id == l.PersonnelId && (p.FullName.Contains(term) || p.PersonnelCode.Contains(term) || p.NationalCode.Contains(term))));

        var (page, size) = Paging(request.Page, request.PageSize, defaultSize: 100);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(l => l.Id).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return Ok(Page(await LoanItemsAsync(items, ct), total, page, size));
    }

    public async Task<FacilityBaseMessageResponse<LoanRequestDetailsDto>> Handle(GetLoanRequestQuery request, CancellationToken ct)
    {
        var loan = await Db.LoanRequests.Include(l => l.History).Include(l => l.Documents).ThenInclude(d => d.File)
                       .FirstOrDefaultAsync(l => l.Id == request.Id, ct);
        if (loan == null || !new[] { K.LoansView, K.ManagerApprovalView, K.CreditApprovalView }.Any(k => CanOn(k, loan)))
            throw FacilityDomainException.NotFound("درخواست یافت نشد.");
        var summary = (await LoanItemsAsync([loan], ct))[0];
        return Ok(new LoanRequestDetailsDto(summary, loan.Registrar.ToDto(),
            loan.History.OrderBy(h => h.At).ThenBy(h => h.Id).Select(h => new LoanRequestHistoryDto(h.From, h.To, h.Stage, h.Reason, h.Description, h.By.ToDto(), h.At)).ToList(),
            loan.Documents.Select(d => d.File.ToDto()).ToList()));
    }

    public async Task<FacilityBaseMessageResponse<LoanBatchDto>> Handle(AddLoanBatchMemberCommand request, CancellationToken ct)
    {
        var batch = await Db.LoanBatches.Include(b => b.Requests).FirstOrDefaultAsync(b => b.Id == request.BatchId, ct)
                    ?? throw FacilityDomainException.NotFound("درخواست یافت نشد.");
        var company = await CompanyInScopeAsync(batch.CompanyId, ct, K.LoansMembersEdit);
        if (!batch.AcceptsNewMembers) throw Invalid("بعد از تأیید اعتبارات امکان افزودن فرد به این درخواست نیست.");
        if (batch.Requests.Any(r => r.PersonnelId == request.Item.PersonnelId && r.Status != LoanRequestStatus.Cancelled))
            throw Invalid("این فرد در همین درخواست وجود دارد.");

        var credit = await CreditAsync(company, Today, ct);
        var plan = credit.Plans.FirstOrDefault(p => p.Plan.Id == batch.PlanId) ?? throw Invalid("طرح این درخواست دیگر در تفاهم‌نامهٔ شرکت نیست.");
        var amount = request.Item.Amount ?? batch.Requests.FirstOrDefault(r => r.Status != LoanRequestStatus.Cancelled)?.Amount
                     ?? throw Invalid("مبلغ وام را وارد کنید.");
        if (amount > plan.RemainingThisMonth) throw Invalid($"مبلغ بیشتر از اعتبار باقی‌ماندهٔ طرح ({PersianText.Rial(plan.RemainingThisMonth)}) است.");

        var person = (await EligiblePersonnelAsync(company.Id, [request.Item.PersonnelId], ct))[request.Item.PersonnelId];
        batch.Add(person.Id, amount, request.Item.PaymentOrder ?? person.Priority, Me, Now);
        Log(ChangeLogCategory.Loan, "افزودن فرد به درخواست", $"{company.Name}: {person.FullName} — {PersianText.Rial(amount)}", company);
        await Db.SaveChangesAsync(ct);
        return Ok(await BatchDtoAsync(batch, ct));
    }

    public async Task<FacilityBaseMessageResponse<LoanBatchDto>> Handle(RemoveLoanBatchMemberCommand request, CancellationToken ct)
    {
        var batch = await Db.LoanBatches.Include(b => b.Requests).ThenInclude(r => r.History).FirstOrDefaultAsync(b => b.Id == request.BatchId, ct)
                    ?? throw FacilityDomainException.NotFound("درخواست یافت نشد.");
        var company = await CompanyInScopeAsync(batch.CompanyId, ct, K.LoansMembersEdit);
        var loan = batch.Requests.FirstOrDefault(r => r.Id == request.RequestId) ?? throw FacilityDomainException.NotFound("درخواست یافت نشد.");
        loan.RemoveFromBatch(Me, Now);
        Log(ChangeLogCategory.Loan, "حذف فرد از درخواست", $"{company.Name}: درخواست {PersianText.Number(loan.Id)}", company,
            new { status = LoanRequestStatus.PendingManager }, new { status = LoanRequestStatus.Cancelled });
        await Db.SaveChangesAsync(ct);
        return Ok(await BatchDtoAsync(batch, ct));
    }

    public async Task<FacilityBaseMessageResponse<LoanRequestListItemDto>> Handle(CancelLoanRequestCommand request, CancellationToken ct)
    {
        var loan = await Db.LoanRequests.Include(l => l.History).FirstOrDefaultAsync(l => l.Id == request.Id, ct);
        if (loan == null || !CanOn(K.LoansCancel, loan)) throw FacilityDomainException.NotFound("درخواست یافت نشد.");
        var company = await CompanyInScopeAsync(loan.CompanyId, ct, K.LoansCancel);
        var reason = await ReasonAsync(request.ReasonId, ReasonType.LoanCancel, "انتخاب دلیل لغو الزامی است.", ct);
        var before = loan.Status;
        loan.Cancel(reason, request.Description, Me, Now);
        Log(ChangeLogCategory.Loan, "لغو درخواست وام", $"درخواست {PersianText.Number(loan.Id)}: {reason.Title}", company,
            new { status = before }, new { status = loan.Status });
        await Db.SaveChangesAsync(ct);
        return Ok((await LoanItemsAsync([loan], ct))[0]);
    }

    /// <summary>فقط پرسنل تأییدشدهٔ همین شرکت که درخواست باز ندارند.</summary>
    private async Task<Dictionary<long, Personnel>> EligiblePersonnelAsync(long companyId, IReadOnlyList<long> ids, CancellationToken ct)
    {
        var people = await Db.Personnel.Where(p => ids.Contains(p.Id) && p.CompanyId == companyId).ToDictionaryAsync(p => p.Id, ct);
        if (ids.Any(id => !people.TryGetValue(id, out var p) || p.Status != PersonnelStatus.Approved))
            throw Invalid("فقط پرسنل تأییدشدهٔ همین شرکت قابل انتخاب است.");
        var open = await Db.LoanRequests.Where(l => ids.Contains(l.PersonnelId) && LoanRequest.OpenStatuses.Contains(l.Status))
            .Select(l => l.PersonnelId).FirstOrDefaultAsync(ct);
        if (open != 0) throw Invalid($"برای «{people[open].FullName}» درخواست باز وجود دارد.");
        return people;
    }

    private async Task<LoanBatchDto> BatchDtoAsync(LoanBatch batch, CancellationToken ct) =>
        new(batch.Id, batch.CompanyId, batch.PlanId, batch.Mode,
            batch.Requests.Where(r => r.Status != LoanRequestStatus.Cancelled).Sum(r => r.Amount),
            await LoanItemsAsync(batch.Requests, ct));
}
