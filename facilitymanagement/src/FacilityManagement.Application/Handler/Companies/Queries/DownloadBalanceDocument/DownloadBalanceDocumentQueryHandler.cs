using FacilityManagement.Contracts.Services.Storage;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Companies.Queries.DownloadBalanceDocument;

public sealed class DownloadBalanceDocumentQueryHandler : CompanyBalanceHandlerBase, IBaseHandler<DownloadBalanceDocumentQuery, BaseMessageResponse<FileContentDto>>
{
    private readonly IFacilityFileStorage _storage;

    public DownloadBalanceDocumentQueryHandler(FacilityHandlerServices services, IFacilityFileStorage storage) : base(services)
    {
        _storage = storage;
    }

    public async Task<BaseMessageResponse<FileContentDto>> Handle(DownloadBalanceDocumentQuery request, CancellationToken ct)
    {
        await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesDocumentsView);
        var doc = await CompanyRepository.BalanceDocuments.Include(d => d.File).FirstOrDefaultAsync(d => d.Id == request.DocumentId && d.CompanyId == request.CompanyId, ct)
                  ?? throw FacilityDomainException.NotFound("مستند یافت نشد.");
        return Ok(await ReadFileAsync(_storage, doc.File, ct));
    }
}
