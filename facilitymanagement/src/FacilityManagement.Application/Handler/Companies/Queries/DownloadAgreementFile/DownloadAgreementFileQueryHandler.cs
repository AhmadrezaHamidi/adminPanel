using FacilityManagement.Contracts.Services.Storage;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Companies.Queries.DownloadAgreementFile;

public sealed class DownloadAgreementFileQueryHandler : CompanyHandlerBase, IBaseHandler<DownloadAgreementFileQuery, BaseMessageResponse<FileContentDto>>
{
    private readonly IFacilityFileStorage _storage;

    public DownloadAgreementFileQueryHandler(FacilityHandlerServices services, IFacilityFileStorage storage) : base(services)
    {
        _storage = storage;
    }

    public async Task<BaseMessageResponse<FileContentDto>> Handle(DownloadAgreementFileQuery request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.CompaniesView);
        if (company.AgreementFile == null) throw FacilityDomainException.NotFound("فایل تفاهم‌نامه بارگذاری نشده است.");
        return Ok(await ReadFileAsync(_storage, company.AgreementFile, ct));
    }
}
