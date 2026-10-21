using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Approvals.Queries.GetPendingCounts;

/// <summary>شمارهٔ روی تب‌ها (قاعدهٔ ۱: «تعداد درخواست‌های در انتظار روی تب»). فقط مراحلی که کاربر مجوز دیدنشان را دارد.</summary>
public sealed record GetPendingCountsQuery : BaseQuery<BaseMessageResponse<PendingCountsDto>>;
