using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Commands.CreateReason;

public sealed record CreateReasonCommand : BaseCommand<BaseMessageResponse<ReasonDto>>
{
    /// <summary>طرحی که این مورد به آن اضافه می‌شود؛ از مسیر خوانده می‌شود.</summary>
    [JsonIgnore, BindNever] public int SchemeId { get; init; }

    [Required] public ReasonType Type { get; init; }

    /// <summary>فیلد ۴۶: ۳ تا ۱۰۰ حرف فارسی</summary>
    [Required, StringLength(100, MinimumLength = 3)] public string Title { get; init; } = null!;
}
