using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Companies.Queries.GetCompany;

public sealed record GetCompanyQuery(long Id) : BaseQuery<BaseMessageResponse<CompanyDetailsDto>>;
