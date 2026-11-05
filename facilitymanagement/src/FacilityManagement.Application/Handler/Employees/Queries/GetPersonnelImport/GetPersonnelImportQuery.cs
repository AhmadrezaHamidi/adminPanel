using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Employees.Queries.GetPersonnelImport;

public sealed record GetPersonnelImportQuery(long BatchId) : BaseQuery<BaseMessageResponse<PersonnelImportResultDto>>;
