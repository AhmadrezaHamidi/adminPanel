
namespace FacilityManagement.Application.Handler.BasicInfo.Queries.GetScheme;

/// <summary>همهٔ ۱۴ مورد فرم طرح در یک پاسخ: هویت طرح، تنظیمات و فهرست‌های دلایلش.</summary>
public sealed record GetSchemeQuery(int SchemeId) : BaseQuery<BaseMessageResponse<SchemeFormDto>>;
