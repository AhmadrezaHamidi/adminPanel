using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.Handler.Companies.Queries.GetCompanyBalances;

public sealed record GetCompanyBalancesQuery(long CompanyId) : BaseQuery<BaseMessageResponse<CompanyBalancesDto>>;
