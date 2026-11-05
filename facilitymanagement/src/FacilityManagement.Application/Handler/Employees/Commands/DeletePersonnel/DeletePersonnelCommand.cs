using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Employees.Commands.DeletePersonnel;

/// <summary>حذف: توضیح (فیلد ۱۳۱، ۵ تا ۵۰۰) و فایل (فیلد ۱۳۳، pdf/jpg/png تا ۵ مگابایت) الزامی.</summary>
public sealed record DeletePersonnelCommand : BaseCommand<BaseMessageResponse<bool>>
{
    [JsonIgnore, BindNever] public long Id { get; init; }
    [Required, StringLength(500, MinimumLength = 5)] public string Description { get; init; } = null!;
    [JsonIgnore, BindNever] public IFormFile? File { get; init; }
}
