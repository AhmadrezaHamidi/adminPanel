using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Queries.GetPlans;

/// <summary>طرح‌های قابل انتخاب (ترکیب نوع عقد × نرخ × مدت) برای فرم شرکت و تخصیص وام.</summary>
public sealed record GetPlansQuery(int SchemeId) : BaseQuery<BaseMessageResponse<PlanListDto>>;
