using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Approvals.Commands.SetPostApprovalStage;

public sealed class SetPostApprovalStageCommandHandler : ApprovalHandlerBase, IBaseHandler<SetPostApprovalStageCommand, BaseMessageResponse<LoanRequestListItemDto>>
{
    public SetPostApprovalStageCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<LoanRequestListItemDto>> Handle(SetPostApprovalStageCommand request, CancellationToken ct)
    {
        var loan = await LoanRepository.Requests.Include(l => l.History).FirstOrDefaultAsync(l => l.Id == request.RequestId, ct);
        if (loan == null || !CanOn(K.CreditApprovalStage, loan)) throw FacilityDomainException.NotFound("درخواست یافت نشد.");
        var company = await CompanyRepository.Companies.FirstAsync(c => c.Id == loan.CompanyId, ct);
        ReasonEntity? reason = null;
        if (request.Stage == PostApprovalStage.RemoteGrantDenied)
            reason = await ReasonAsync(request.ReasonId, ReasonType.RemoteGrantDenied, company.SchemeId,
                "برای «عدم اعطای تسهیلات غیرحضوری» انتخاب دلیل الزامی است.", ct);
        var before = loan.PostStage;
        loan.SetPostStage(request.Stage, reason, string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(), Me, Now);
        Log(ChangeLogCategory.Loan, "تغییر مرحلهٔ پس از تأیید", $"{company.Name}: درخواست {PersianText.Number(loan.Id)} — {await PersonnelNameAsync(loan.PersonnelId, ct)}", company, new { stage = before }, new { stage = loan.PostStage });
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok((await LoanItemsAsync(new[] { loan }, ct))[0]);
    }
}
