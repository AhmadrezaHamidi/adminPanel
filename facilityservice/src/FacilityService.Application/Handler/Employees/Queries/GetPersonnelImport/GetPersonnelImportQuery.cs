using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.Handler.Employees.Queries.GetPersonnelImport;

public sealed record GetPersonnelImportQuery(long BatchId) : BaseQuery<BaseMessageResponse<PersonnelImportResultDto>>;
