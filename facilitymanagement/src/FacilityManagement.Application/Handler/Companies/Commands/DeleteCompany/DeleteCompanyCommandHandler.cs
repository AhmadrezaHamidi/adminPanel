using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Companies.Commands.DeleteCompany;

public sealed class DeleteCompanyCommandHandler : CompanyHandlerBase, IBaseHandler<DeleteCompanyCommand, BaseMessageResponse<bool>>
{
    public DeleteCompanyCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<bool>> Handle(DeleteCompanyCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.Id, ct, K.CompaniesDelete);
        var hasApprovedLoans = await LoanRepository.Requests.AnyAsync(l => l.CompanyId == company.Id && l.Status == LoanRequestStatus.Approved, ct);
        var hasOpenLoans = await LoanRepository.Requests.AnyAsync(l => l.CompanyId == company.Id && LoanRequestRules.OpenStatuses.Contains(l.Status), ct);
        var statusBefore = company.Status;
        company.Delete(request.Description, hasApprovedLoans, hasOpenLoans, Now);
        Log(ChangeLogCategory.Company, "حذف شرکت", $"{company.Name} — {request.Description.Trim()}", company,
            new { status = statusBefore }, new { status = company.Status },
            RestoreKinds.CompanyDelete, new CompanyDeleteRestorePayload(company.Id, statusBefore, company.Version));
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(true);
    }
}
