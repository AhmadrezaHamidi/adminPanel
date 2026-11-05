using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Loans.Queries.GetLoanRequest;

public sealed class GetLoanRequestQueryHandler : LoanHandlerBase, IBaseHandler<GetLoanRequestQuery, BaseMessageResponse<LoanRequestDetailsDto>>
{
    public GetLoanRequestQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<LoanRequestDetailsDto>> Handle(GetLoanRequestQuery request, CancellationToken ct)
    {
        var loan = await LoanRepository.Requests.Include(l => l.History).Include(l => l.Documents).ThenInclude(d => d.File)
                       .FirstOrDefaultAsync(l => l.Id == request.Id, ct);
        if (loan == null || !new[] { K.LoansView, K.ManagerApprovalView, K.CreditApprovalView }.Any(k => CanOn(k, loan)) || !CanSeeStage(loan))
            throw FacilityDomainException.NotFound("درخواست یافت نشد.");
        var summary = (await LoanItemsAsync(new[] { loan }, ct))[0];
        return Ok(new LoanRequestDetailsDto(summary, loan.Registrar.ToDto(),
            loan.History.OrderBy(h => h.At).ThenBy(h => h.Id).Select(h => new LoanRequestHistoryDto(h.From, h.To, h.Stage, h.Reason, h.Description, h.By.ToDto(), h.At)).ToList(),
            loan.Documents.Select(d => d.File.ToDto()).ToList()));
    }
}
