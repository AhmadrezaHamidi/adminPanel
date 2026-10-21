using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Loans.Queries.PreviewLoanRequest;

/// <summary>
/// پیش‌نمایش و اعتبارسنجی زندهٔ فرم (هینت‌ها): مجموع، مجاز بودن، «حداکثر تا N نفر با این مبلغ».
/// فرانت هم محاسبه می‌کند؛ این Endpoint همان قواعد سرور را برمی‌گرداند تا ناهماهنگ نشوند.
/// </summary>
public sealed record PreviewLoanRequestQuery : BaseQuery<BaseMessageResponse<LoanRequestPreviewDto>>
{
    [JsonIgnore, BindNever] public long CompanyId { get; init; }
    [Required, Range(1, int.MaxValue)] public int PlanId { get; init; }
    public DateOnly? BaseDate { get; init; }
    [Required] public AllocationMode Mode { get; init; }
    [Range(0, 4_000_000_000)] public long? Amount { get; init; }
    public IReadOnlyList<LoanRequestItemInput> Items { get; init; } = new List<LoanRequestItemInput>();
}
