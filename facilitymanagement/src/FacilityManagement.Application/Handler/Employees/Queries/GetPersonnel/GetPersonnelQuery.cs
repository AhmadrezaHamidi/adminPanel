using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Employees.Queries.GetPersonnel;

public sealed record GetPersonnelQuery(long Id) : BaseQuery<BaseMessageResponse<PersonnelDetailsDto>>;
