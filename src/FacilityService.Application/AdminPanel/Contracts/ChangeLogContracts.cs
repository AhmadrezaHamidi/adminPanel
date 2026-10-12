using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using FacilityService.Application.Common;

namespace FacilityService.Application.AdminPanel.Contracts.ChangeLogs;

// ══ تب «گزارش تغییرات» — US-A4، معیارهای ۵.۸ ══
// هر ثبت، ویرایش، لغو، حذف و تصمیم با کاربر، زمان و جزئیات (مقدار قبلی و جدید).
// دستهٔ «کاربران» از Identity می‌آید (GET UserManagement/SecurityAudit)؛ بقیه از Facility.

public enum ChangeLogCategory : byte { Company = 1, Personnel = 2, Loan = 3, User = 4 }

public sealed record SearchChangeLogsQuery : FacilityPagedQuery<FacilityBaseMessageResponse<FacilityPagedResponse<ChangeLogItemDto>>>
{
    public ChangeLogCategory? Category { get; init; }
    public long? CompanyId { get; init; }
    public int? PanelUserId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
}

/// <param name="CanRestore">فقط ادمین و فقط عملیات قابل بازگردانی</param>
public sealed record ChangeLogItemDto(
    long Id, DateTime At, RegistrarDto User, ChangeLogCategory Category, string Action, string Details,
    string? Before, string? After, long? CompanyId, bool CanRestore, DateTime? RestoredAt);

public sealed record ExportChangeLogsQuery : FacilityBaseQuery<FacilityBaseMessageResponse<FileUpload>>
{
    public ChangeLogCategory? Category { get; init; }
    public long? CompanyId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
}

/// <summary>بازگردانی یک عملیات (US-A4). ⚠ Q16: فهرست عملیات قابل بازگردانی باید تعیین شود.</summary>
public sealed record RestoreChangeCommand : FacilityBaseCommand<FacilityBaseMessageResponse<ChangeLogItemDto>>
{
    [System.Text.Json.Serialization.JsonIgnore, BindNever] public long Id { get; init; }
    [Required, StringLength(500, MinimumLength = 5)] public string Description { get; init; } = null!;
}
