using FacilityManagement.Contracts.Services.Storage;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Approvals.Commands.DecideLoanRequests;

public sealed class DecideLoanRequestsCommandHandler : ApprovalHandlerBase, IBaseHandler<DecideLoanRequestsCommand, BaseMessageResponse<DecisionResultDto>>
{
    private readonly IFacilityFileStorage _storage;

    public DecideLoanRequestsCommandHandler(FacilityHandlerServices services, IFacilityFileStorage storage) : base(services)
    {
        _storage = storage;
    }

    public async Task<BaseMessageResponse<DecisionResultDto>> Handle(DecideLoanRequestsCommand request, CancellationToken ct)
    {
        var approve = request.Decision == DecisionType.Approve;
        var key = DecideKey(request.Stage, approve);
        if (!Permissions.HasAnywhere(key)) throw FacilityDomainException.Forbidden("به این عملیات دسترسی ندارید.");
        var ids = request.RequestIds.Distinct().ToList();
        if (ids.Count == 0) throw Invalid("حداقل یک درخواست انتخاب کنید.");

        // دلیل‌ها به طرح تعلق دارند و یک دسته می‌تواند شرکت‌هایی از چند طرح داشته باشد، پس
        // دلیل بدون قید طرح خوانده و تطابقش برای هر ردیف بررسی می‌شود.
        ReasonEntity? rejectReason = null;
        var description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        // QA: در صف «تأیید مدیر شرکت» دلیل و توضیح رد اختیاری است؛ در «تأیید اعتبارات» مثل قبل الزامی
        var optionalReject = request.Stage == ApprovalStage.Manager;
        if (!approve && !(optionalReject && request.ReasonId is null or <= 0))
            rejectReason = await ReasonAnySchemeAsync(request.ReasonId, ReasonType.LoanReject, "برای رد، انتخاب دلیل الزامی است.", ct);
        if (!approve && !optionalReject && description == null) throw Invalid("برای رد، درج توضیحات الزامی است.");
        // US-A6: تصمیم ادمین در «تأیید اعتبارات» با الصاق فایل اجباری است (توضیحات طبق QA اختیاری)؛
        // برای سایر نقش‌ها و در صف مدیر شرکت اختیاری (قاعدهٔ فرایندی ۵). هر دو صف multipart هستند و پیوست می‌پذیرند.
        if (IsSystemAdmin && request.Stage == ApprovalStage.Credit)
        {
            if (request.Attachment == null) throw Invalid("برای تصمیم ادمین، الصاق فایل الزامی است.");
        }

        // مرحلهٔ پس از تأیید در همین تصمیم (درخواست فرانت): کلید جدا دارد و فقط در تأیید معنی دارد.
        ReasonEntity? postReason = null;
        if (request.PostStage is { } postStage)
        {
            if (!approve) throw Invalid("«مرحلهٔ پس از تأیید» فقط در تأیید قابل ثبت است.");
            if (!Permissions.HasAnywhere(K.CreditApprovalStage))
                throw FacilityDomainException.Forbidden("به ثبت «مرحلهٔ پس از تأیید» دسترسی ندارید.");
            if (postStage == PostApprovalStage.RemoteGrantDenied)
                postReason = await ReasonAnySchemeAsync(request.PostStageReasonId, ReasonType.RemoteGrantDenied,
                    "برای «عدم اعطای تسهیلات غیرحضوری» انتخاب دلیل الزامی است.", ct);
        }

        var loans = await LoanRepository.Requests.Include(l => l.History).Where(l => ids.Contains(l.Id)).ToDictionaryAsync(l => l.Id, ct);
        var inScope = loans.Values.Where(l => CanOn(key, l)).ToList();
        var companyIds = inScope.Select(l => l.CompanyId).Distinct().ToList();
        var companies = await CompanyRepository.Companies.Where(c => companyIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, ct);

        StoredFileEntity? attachment = null;
        if (request.Attachment != null)
            attachment = await StoreAsync(_storage, request.Attachment, FileRules.LetterExtensions, FileRules.FiveMb, required: false, ct);

        var stageTitle = request.Stage == ApprovalStage.Manager ? "مدیر شرکت" : "تأیید اعتبارات";
        var skipped = new List<SkippedRequestDto>();
        var processed = 0;
        foreach (var id in ids)
        {
            if (!loans.TryGetValue(id, out var loan) || !CanOn(key, loan)) { skipped.Add(new(id, "خارج از دامنهٔ شما")); continue; }
            var company = companies[loan.CompanyId];
            if (rejectReason != null && rejectReason.SchemeId != company.SchemeId)
            {
                skipped.Add(new(id, "دلیل انتخاب‌شده به طرح این شرکت تعلق ندارد"));
                continue;
            }
            if (postReason != null && postReason.SchemeId != company.SchemeId)
            {
                skipped.Add(new(id, "دلیل «عدم اعطای غیرحضوری» به طرح این شرکت تعلق ندارد"));
                continue;
            }
            var reasonTitle = rejectReason?.Title;
            var before = loan.Status;
            if (!loan.TryDecide(request.Stage, approve, reasonTitle, description, Me, Now))
            {
                skipped.Add(new(id, "در این مرحله نیست"));
                continue;
            }
            if (attachment != null) loan.AttachDocument(attachment);
            // فقط درخواستی که با همین تصمیم تأییدشده شد (تأیید اعتبارات).
            if (request.PostStage is { } stage && loan.Status == LoanRequestStatus.Approved && CanOn(K.CreditApprovalStage, loan))
                loan.SetPostStage(stage, postReason, description, Me, Now);
            processed++;
            Log(ChangeLogCategory.Loan, approve ? "تأیید درخواست" : "رد درخواست",
                $"{stageTitle}: {company.Name}: درخواست {PersianText.Number(loan.Id)} — {await PersonnelNameAsync(loan.PersonnelId, ct)}" + (reasonTitle != null ? $" — {reasonTitle}" : ""), company,
                new { status = before }, new { status = loan.Status });
        }
        if (processed == 0 && attachment != null) FileRepository.Remove(attachment);
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(new DecisionResultDto(processed, skipped),
            $"{PersianText.Number(processed)} درخواست {(approve ? "تأیید" : "رد")} شد" + (skipped.Count > 0 ? $"؛ {PersianText.Number(skipped.Count)} مورد انجام نشد." : "."));
    }
}
