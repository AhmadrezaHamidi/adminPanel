using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FacilityManagement.Contracts.Approvals.ReadModels;

/// <summary>تعداد در انتظار روی تب‌ها؛ null یعنی کاربر آن صف را نمی‌بیند. (تأیید پرسنل و تأیید شعبهٔ دیجیتال حذف شدند.)</summary>
public sealed record PendingCountsDto(int? ManagerApproval, int? CreditApproval);
