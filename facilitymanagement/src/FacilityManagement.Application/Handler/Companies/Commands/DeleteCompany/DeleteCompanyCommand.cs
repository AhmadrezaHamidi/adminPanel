using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Companies.Commands.DeleteCompany;

/// <summary>حذف شرکت (نرم؛ در داشبورد «شرکت‌های حذف‌شده» می‌ماند). فقط وقتی درخواست تأییدشده ندارد.</summary>
public sealed record DeleteCompanyCommand : BaseCommand<BaseMessageResponse<bool>>
{
    [JsonIgnore, BindNever] public long Id { get; init; }
    [Required, StringLength(500, MinimumLength = 5)] public string Description { get; init; } = null!;
}
