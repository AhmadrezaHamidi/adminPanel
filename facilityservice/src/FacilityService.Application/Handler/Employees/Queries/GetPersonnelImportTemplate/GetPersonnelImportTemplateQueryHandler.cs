using System.Text.Json;
using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using FacilityService.Contracts.Common;
using FacilityService.Contracts.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.Handler.Employees.Queries.GetPersonnelImportTemplate;

public sealed class GetPersonnelImportTemplateQueryHandler(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time, IFacilityFileStorage storage)
    : PersonnelHandlerBase(db, user, time), IRequestHandler<GetPersonnelImportTemplateQuery, FacilityBaseMessageResponse<FileLinkDto>>
{
    public async Task<FacilityBaseMessageResponse<FileLinkDto>> Handle(GetPersonnelImportTemplateQuery request, CancellationToken ct) =>
        Ok(await ExportAsync(storage, "personnel-sample.xlsx", PersonnelSheetReader.TemplateXlsx(), ct));
}
