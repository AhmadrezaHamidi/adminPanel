using FacilityService.Application.AdminPanel.Contracts;
using FacilityService.Application.AdminPanel.Contracts.Approvals;
using FacilityService.Application.AdminPanel.Contracts.Loans;
using FacilityService.Application.AdminPanel.Data;
using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.AdminPanel.Handlers;

/// <summary>
/// تب‌های «تأیید مدیر شرکت» و «تأیید اعتبارات» و مرحلهٔ «تأیید شعبهٔ دیجیتال».
/// تصمیم گروهی در یک SaveChanges (قاعدهٔ ۳)؛ رد گروهی: یک دلیل و توضیح برای همه (قاعدهٔ ۷).
/// </summary>
public sealed class ApprovalHandlers(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time, IFacilityFileStorage storage)
    : FacilityPanelHandlerBase(db, user, time),
      IRequestHandler<GetApprovalQueueQuery, FacilityBaseMessageResponse<FacilityPagedResponse<LoanRequestListItemDto>>>,
      IRequestHandler<DecideLoanRequestsCommand, FacilityBaseMessageResponse<DecisionResultDto>>,
      IRequestHandler<SetPostApprovalStageCommand, FacilityBaseMessageResponse<LoanRequestListItemDto>>,
      IRequestHandler<GetPendingCountsQuery, FacilityBaseMessageResponse<PendingCountsDto>>
{
    private string ViewKey(ApprovalStage stage) => stage switch
    {
        ApprovalStage.Manager => K.ManagerApprovalView,
        ApprovalStage.Credit => K.CreditApprovalView,
        _ => Permissions.HasAnywhere(K.DigitalApprovalDecide) ? K.DigitalApprovalDecide : K.CreditApprovalView,
    };

    private static string DecideKey(ApprovalStage stage, bool approve) => (stage, approve) switch
    {
        (ApprovalStage.Manager, true) => K.ManagerApprovalApprove,
        (ApprovalStage.Manager, false) => K.ManagerApprovalReject,
        (ApprovalStage.Credit, true) => K.CreditApprovalApprove,
        (ApprovalStage.Credit, false) => K.CreditApprovalReject,
        _ => K.DigitalApprovalDecide,
    };

    /// <summary>
    /// بدون فیلتر وضعیت: مدیر شرکت و دیجیتال فقط منتظر تصمیم؛ اعتبارات منتظر + تأییدشده/ردشده (برای «مرحلهٔ پس از تأیید»، مثل نمونهٔ پنل).
    /// </summary>
    private static LoanRequestStatus[] DefaultStatuses(ApprovalStage stage) => stage switch
    {
        ApprovalStage.Manager => [LoanRequestStatus.PendingManager],
        ApprovalStage.Credit => [LoanRequestStatus.PendingCredit, LoanRequestStatus.RejectedByCredit, LoanRequestStatus.PendingDigital, LoanRequestStatus.Approved],
        _ => [LoanRequestStatus.PendingDigital],
    };

    public async Task<FacilityBaseMessageResponse<FacilityPagedResponse<LoanRequestListItemDto>>> Handle(GetApprovalQueueQuery request, CancellationToken ct)
    {
        var query = ScopedLoans(ViewKey(request.Stage));
        if (request.CompanyId != null) query = query.Where(l => l.CompanyId == request.CompanyId);
        var statuses = request.Status is { } s ? [s] : DefaultStatuses(request.Stage);
        query = query.Where(l => statuses.Contains(l.Status));
        var term = request.Term?.Trim();
        if (!string.IsNullOrEmpty(term))
            query = query.Where(l => Db.Personnel.Any(p => p.Id == l.PersonnelId && (p.FullName.Contains(term) || p.PersonnelCode.Contains(term))));

        var (page, size) = Paging(request.Page, request.PageSize);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(l => l.Status).ThenBy(l => l.CompanyId).ThenBy(l => l.PaymentOrder).ThenByDescending(l => l.Id)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return Ok(Page(await LoanItemsAsync(items, ct), total, page, size));
    }

    public async Task<FacilityBaseMessageResponse<DecisionResultDto>> Handle(DecideLoanRequestsCommand request, CancellationToken ct)
    {
        var approve = request.Decision == DecisionType.Approve;
        var key = DecideKey(request.Stage, approve);
        if (!Permissions.HasAnywhere(key)) throw FacilityDomainException.Forbidden("به این عملیات دسترسی ندارید.");
        var ids = request.RequestIds.Distinct().ToList();
        if (ids.Count == 0) throw Invalid("حداقل یک درخواست انتخاب کنید.");

        string? reasonTitle = null;
        var description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        if (!approve)
        {
            reasonTitle = (await ReasonAsync(request.ReasonId, ReasonType.LoanReject, "برای رد، انتخاب دلیل الزامی است.", ct)).Title;
            if (description == null) throw Invalid("برای رد، درج توضیحات الزامی است.");
        }

        var loans = await Db.LoanRequests.Include(l => l.History).Where(l => ids.Contains(l.Id)).ToDictionaryAsync(l => l.Id, ct);
        var inScope = loans.Values.Where(l => CanOn(key, l)).ToList();
        var companyIds = inScope.Select(l => l.CompanyId).Distinct().ToList();
        var companies = await Db.Companies.Where(c => companyIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, ct);
        var schemeIds = companies.Values.Select(c => c.SchemeId).Distinct().ToList();
        var digital = await Db.SchemeSettings.Where(x => schemeIds.Contains(x.SchemeId)).ToDictionaryAsync(x => x.SchemeId, x => x.DigitalApprovalEnabled, ct);

        StoredFile? attachment = null;
        if (request.Attachment != null)
            attachment = await StoreAsync(storage, request.Attachment, FileRules.LetterExtensions, FileRules.FiveMb, required: false, ct);

        var stageTitle = request.Stage switch { ApprovalStage.Manager => "مدیر شرکت", ApprovalStage.Credit => "تأیید اعتبارات", _ => "شعبهٔ دیجیتال" };
        var skipped = new List<SkippedRequestDto>();
        var processed = 0;
        foreach (var id in ids)
        {
            if (!loans.TryGetValue(id, out var loan) || !CanOn(key, loan)) { skipped.Add(new(id, "خارج از دامنهٔ شما")); continue; }
            var company = companies[loan.CompanyId];
            var before = loan.Status;
            if (!loan.TryDecide(request.Stage, approve, digital.GetValueOrDefault(company.SchemeId), reasonTitle, description, Me, Now))
            {
                skipped.Add(new(id, "در این مرحله نیست"));
                continue;
            }
            if (attachment != null) loan.AttachDocument(attachment);
            processed++;
            Log(ChangeLogCategory.Loan, approve ? "تأیید درخواست" : "رد درخواست",
                $"{stageTitle}: درخواست {PersianText.Number(loan.Id)}" + (reasonTitle != null ? $" — {reasonTitle}" : ""), company,
                new { status = before }, new { status = loan.Status });
        }
        if (processed == 0 && attachment != null) Db.Files.Remove(attachment);
        await Db.SaveChangesAsync(ct);
        return Ok(new DecisionResultDto(processed, skipped),
            $"{PersianText.Number(processed)} درخواست {(approve ? "تأیید" : "رد")} شد" + (skipped.Count > 0 ? $"؛ {PersianText.Number(skipped.Count)} مورد انجام نشد." : "."));
    }

    public async Task<FacilityBaseMessageResponse<LoanRequestListItemDto>> Handle(SetPostApprovalStageCommand request, CancellationToken ct)
    {
        var loan = await Db.LoanRequests.Include(l => l.History).FirstOrDefaultAsync(l => l.Id == request.RequestId, ct);
        if (loan == null || !CanOn(K.CreditApprovalStage, loan)) throw FacilityDomainException.NotFound("درخواست یافت نشد.");
        var company = await Db.Companies.FirstAsync(c => c.Id == loan.CompanyId, ct);
        Reason? reason = null;
        if (request.Stage == PostApprovalStage.RemoteGrantDenied)
            reason = await ReasonAsync(request.ReasonId, ReasonType.RemoteGrantDenied, "برای «عدم اعطای تسهیلات غیرحضوری» انتخاب دلیل الزامی است.", ct);
        var before = loan.PostStage;
        loan.SetPostStage(request.Stage, reason, string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(), Me, Now);
        Log(ChangeLogCategory.Loan, "تغییر مرحلهٔ پس از تأیید", $"درخواست {PersianText.Number(loan.Id)}", company, new { stage = before }, new { stage = loan.PostStage });
        await Db.SaveChangesAsync(ct);
        return Ok((await LoanItemsAsync([loan], ct))[0]);
    }

    public async Task<FacilityBaseMessageResponse<PendingCountsDto>> Handle(GetPendingCountsQuery request, CancellationToken ct)
    {
        async Task<int?> Loans(string key, LoanRequestStatus status) =>
            Permissions.HasAnywhere(key) ? await ScopedLoans(key).CountAsync(l => l.Status == status, ct) : null;

        int? personnel = null;
        if (Permissions.HasAnywhere(K.PersonnelApprove))
        {
            var companies = ScopedCompanies(K.PersonnelApprove).Select(c => c.Id);
            personnel = await Db.Personnel.CountAsync(p => p.Status == PersonnelStatus.PendingManager && companies.Contains(p.CompanyId), ct);
        }
        return Ok(new PendingCountsDto(
            personnel,
            await Loans(K.ManagerApprovalView, LoanRequestStatus.PendingManager),
            await Loans(K.CreditApprovalView, LoanRequestStatus.PendingCredit),
            await Loans(K.DigitalApprovalDecide, LoanRequestStatus.PendingDigital)));
    }
}
