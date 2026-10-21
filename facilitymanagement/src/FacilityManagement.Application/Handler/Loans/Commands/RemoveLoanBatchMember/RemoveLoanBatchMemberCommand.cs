using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Loans.Commands.RemoveLoanBatchMember;

/// <summary>US-D4: حذف فرد از ثبت (قبل از هر تصمیم) — درخواست او لغو می‌شود.</summary>
public sealed record RemoveLoanBatchMemberCommand(long BatchId, long RequestId) : BaseCommand<BaseMessageResponse<LoanBatchDto>>;
