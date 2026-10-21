using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.Handler.Companies.Queries.GetBalanceDocuments;

public sealed class GetBalanceDocumentsQueryHandler : CompanyBalanceHandlerBase, IBaseHandler<GetBalanceDocumentsQuery, BaseMessageResponse<IReadOnlyList<BalanceDocumentDto>>>
{
    public GetBalanceDocumentsQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<IReadOnlyList<BalanceDocumentDto>>> Handle(GetBalanceDocumentsQuery request, CancellationToken ct)
    {
        await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesDocumentsView);
        return Ok(await DocumentsAsync(request.CompanyId, request.Month, ct));
    }
}
