using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Loans.Commands.CancelLoanRequest;

/// <summary>US-D5: لغو درخواست یک نفر تا قبل از تأیید اعتبارات؛ دلیل از فهرست (قاعدهٔ ۸) + توضیح.</summary>
public sealed record CancelLoanRequestCommand : BaseCommand<BaseMessageResponse<LoanRequestListItemDto>>
{
    [JsonIgnore, BindNever] public long Id { get; init; }
    [Required, Range(1, int.MaxValue)] public int ReasonId { get; init; }
    [Required, StringLength(1000, MinimumLength = 5)] public string Description { get; init; } = null!;
}
