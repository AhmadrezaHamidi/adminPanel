using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Commands.UpdateReason;

public sealed record UpdateReasonCommand : BaseCommand<BaseMessageResponse<ReasonDto>>
{
    [JsonIgnore, BindNever] public int SchemeId { get; init; }
    [JsonIgnore, BindNever] public int Id { get; init; }
    [Required, StringLength(100, MinimumLength = 3)] public string Title { get; init; } = null!;
    public bool IsActive { get; init; } = true;
    [Range(0, 1000)] public int SortOrder { get; init; }
}
