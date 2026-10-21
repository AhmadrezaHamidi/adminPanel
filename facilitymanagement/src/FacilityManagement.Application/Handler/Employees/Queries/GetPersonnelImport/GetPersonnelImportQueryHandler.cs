using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Employees.Queries.GetPersonnelImport;

public sealed class GetPersonnelImportQueryHandler : PersonnelHandlerBase, IBaseHandler<GetPersonnelImportQuery, BaseMessageResponse<PersonnelImportResultDto>>
{
    public GetPersonnelImportQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<PersonnelImportResultDto>> Handle(GetPersonnelImportQuery request, CancellationToken ct)
    {
        var batch = await PersonnelRepository.Imports.FirstOrDefaultAsync(b => b.Id == request.BatchId, ct) ?? throw FacilityDomainException.NotFound("بارگذاری یافت نشد.");
        await CompanyInScopeAsync(batch.CompanyId, ct, K.PersonnelUpload);
        var errors = JsonSerializer.Deserialize<List<PersonnelImportErrorDto>>(batch.ErrorsJson, Json) ?? new List<PersonnelImportErrorDto>();
        return Ok(new PersonnelImportResultDto(batch.Id, batch.TotalRows, batch.Accepted, batch.Rejected, errors));
    }
}
