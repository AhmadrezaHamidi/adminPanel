using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Loans.Commands.RemoveLoanBatchMember;

public sealed class RemoveLoanBatchMemberCommandHandler : LoanHandlerBase, IBaseHandler<RemoveLoanBatchMemberCommand, BaseMessageResponse<LoanBatchDto>>
{
    public RemoveLoanBatchMemberCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<LoanBatchDto>> Handle(RemoveLoanBatchMemberCommand request, CancellationToken ct)
    {
        var batch = await LoanRepository.Batches.Include(b => b.Requests).ThenInclude(r => r.History).FirstOrDefaultAsync(b => b.Id == request.BatchId, ct)
                    ?? throw FacilityDomainException.NotFound("درخواست یافت نشد.");
        var company = await CompanyInScopeAsync(batch.CompanyId, ct, K.LoansMembersEdit);
        var loan = batch.Requests.FirstOrDefault(r => r.Id == request.RequestId) ?? throw FacilityDomainException.NotFound("درخواست یافت نشد.");
        var before = loan.Status;
        loan.RemoveFromBatch(Me, Now);
        Log(ChangeLogCategory.Loan, "حذف فرد از درخواست", $"{company.Name}: درخواست {PersianText.Number(loan.Id)} — {await PersonnelNameAsync(loan.PersonnelId, ct)}", company,
            new { status = before }, new { status = LoanRequestStatus.Cancelled });
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(await BatchDtoAsync(batch, ct));
    }
}
