using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Loans.Queries.GetCompanyCredit;

/// <summary>اعتبار و بنر وضعیت شرکت (US-E4، D2). BaseDate پیش‌فرض امروز.</summary>
public sealed record GetCompanyCreditQuery(long CompanyId, DateOnly? BaseDate)
    : BaseQuery<BaseMessageResponse<CompanyCreditDto>>;
