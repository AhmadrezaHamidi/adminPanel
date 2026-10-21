using FacilityManagement.Contracts.Services.Storage;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Employees.Queries.GetPersonnelImportTemplate;

public sealed class GetPersonnelImportTemplateQueryHandler : PersonnelHandlerBase, IBaseHandler<GetPersonnelImportTemplateQuery, BaseMessageResponse<FileLinkDto>>
{
    private readonly IFacilityFileStorage _storage;

    public GetPersonnelImportTemplateQueryHandler(FacilityHandlerServices services, IFacilityFileStorage storage) : base(services)
    {
        _storage = storage;
    }

    public async Task<BaseMessageResponse<FileLinkDto>> Handle(GetPersonnelImportTemplateQuery request, CancellationToken ct) =>
        Ok(await ExportAsync(_storage, "personnel-sample.xlsx", PersonnelSheetReader.TemplateXlsx(), ct));
}
