using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Companies.Queries.SearchCompanies;

public sealed record SearchCompaniesQuery : FacilityPagedQuery<BaseMessageResponse<CompanySearchResultDto>>
{
    public CompanyStatus? Status { get; init; }

    /// <summary>فقط برای ادمین/دیجیتال معنی دارد؛ برای کاربر شعبه نادیده گرفته می‌شود (دامنه‌اش ثابت است).</summary>
    [StringLength(50)] public string? BranchCode { get; init; }
}
