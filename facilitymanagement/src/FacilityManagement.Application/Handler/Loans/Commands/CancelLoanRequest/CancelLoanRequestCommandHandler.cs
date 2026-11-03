using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Loans.Commands.CancelLoanRequest;

public sealed class CancelLoanRequestCommandHandler : LoanHandlerBase, IBaseHandler<CancelLoanRequestCommand, BaseMessageResponse<LoanRequestListItemDto>>
{
    public CancelLoanRequestCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<LoanRequestListItemDto>> Handle(CancelLoanRequestCommand request, CancellationToken ct)
    {
        var loan = await LoanRepository.Requests.Include(l => l.History).FirstOrDefaultAsync(l => l.Id == request.Id, ct);
        if (loan == null || !CanOn(K.LoansCancel, loan)) throw FacilityDomainException.NotFound("درخواست یافت نشد.");
        var company = await CompanyInScopeAsync(loan.CompanyId, ct, K.LoansCancel);
        var reason = await ReasonAsync(request.ReasonId, ReasonType.LoanCancel, company.SchemeId, "انتخاب دلیل لغو الزامی است.", ct);
        var before = loan.Status;
        loan.Cancel(reason, request.Description, Me, Now);
        Log(ChangeLogCategory.Loan, "لغو درخواست وام", $"{company.Name}: درخواست {PersianText.Number(loan.Id)} — {await PersonnelNameAsync(loan.PersonnelId, ct)}: {reason.Title}", company,
            new { status = before }, new { status = loan.Status });
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok((await LoanItemsAsync(new[] { loan }, ct))[0]);
    }
}
