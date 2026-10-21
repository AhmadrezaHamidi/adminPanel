namespace FacilityManagement.Domain.Rules;

/// <summary>قاعده‌های فهرست‌های داینامیک (ReasonEntity).</summary>
public static class ReasonRules
{
    public static ReasonEntity Create(int schemeId, ReasonType type, string title, int sortOrder)
    {
        var reason = new ReasonEntity { SchemeId = schemeId, Type = type, SortOrder = sortOrder, IsActive = true };
        reason.Rename(title);
        return reason;
    }

    public static void Rename(this ReasonEntity reason, string title)
    {
        title = (title ?? "").Trim();
        if (title.Length is < 3 or > 100) throw new FacilityDomainException("عنوان دلیل باید ۳ تا ۱۰۰ حرف باشد.");
        reason.Title = title;
    }

    public static void Update(this ReasonEntity reason, string title, bool isActive, int sortOrder)
    {
        reason.Rename(title);
        reason.IsActive = isActive;
        reason.SortOrder = sortOrder;
    }

    /// <summary>حذف نرم: رکوردهای قدیمی که این دلیل را دارند سالم می‌مانند.</summary>
    public static void Deactivate(this ReasonEntity reason) => reason.IsActive = false;
}
