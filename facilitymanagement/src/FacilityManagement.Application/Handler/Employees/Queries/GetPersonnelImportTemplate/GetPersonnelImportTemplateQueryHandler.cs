using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Employees.Queries.GetPersonnelImportTemplate;

public sealed class GetPersonnelImportTemplateQueryHandler : PersonnelHandlerBase, IBaseHandler<GetPersonnelImportTemplateQuery, BaseMessageResponse<FileContentDto>>
{
    public GetPersonnelImportTemplateQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<FileContentDto>> Handle(GetPersonnelImportTemplateQuery request, CancellationToken ct) =>
        Ok(await ExportAsync("personnel-sample.xlsx", PersonnelSheetReader.TemplateXlsx()));
}
