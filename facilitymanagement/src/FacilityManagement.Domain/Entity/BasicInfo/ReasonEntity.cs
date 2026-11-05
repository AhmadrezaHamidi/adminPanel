namespace FacilityManagement.Domain.Entity;

/// <summary>
/// فهرست‌های داینامیک اطلاعات پایه (دلایل لغو، رد، نوع مستند، ...). هر دلیل به یک طرح تعلق دارد
/// (فهرست‌های ۱۱ تا ۱۴ فرم طرح). حذف نرم با IsActive.
/// </summary>
public partial class ReasonEntity
{
    public int Id { get; set; }

    /// <summary>طرحی که این دلیل به آن تعلق دارد.</summary>
    public int SchemeId { get; set; }

    public ReasonType Type { get; set; }

    public string Title { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }
}
