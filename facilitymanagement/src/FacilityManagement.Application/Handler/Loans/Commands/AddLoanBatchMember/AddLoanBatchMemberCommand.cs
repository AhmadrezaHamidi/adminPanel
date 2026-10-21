using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Loans.Commands.AddLoanBatchMember;

/// <summary>US-D4: افزودن فرد به یک ثبت (قبل از تأیید اعتبارات).</summary>
public sealed record AddLoanBatchMemberCommand : BaseCommand<BaseMessageResponse<LoanBatchDto>>
{
    [JsonIgnore, BindNever] public long BatchId { get; init; }
    [Required] public LoanRequestItemInput Item { get; init; } = null!;
}
