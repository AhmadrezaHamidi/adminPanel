using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.Handler.Employees.Queries.GetPersonnel;

public sealed record GetPersonnelQuery(long Id) : BaseQuery<BaseMessageResponse<PersonnelDetailsDto>>;
