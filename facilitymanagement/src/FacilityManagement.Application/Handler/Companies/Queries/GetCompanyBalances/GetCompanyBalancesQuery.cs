using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Companies.Queries.GetCompanyBalances;

public sealed record GetCompanyBalancesQuery(long CompanyId) : BaseQuery<BaseMessageResponse<CompanyBalancesDto>>;
