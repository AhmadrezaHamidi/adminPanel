using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Commands.DeleteReason;

/// <summary>حذف نرم (غیرفعال)؛ رکوردهای قدیمی که این دلیل را دارند سالم می‌مانند.</summary>
public sealed record DeleteReasonCommand(int SchemeId, int Id) : BaseCommand<BaseMessageResponse<bool>>;
