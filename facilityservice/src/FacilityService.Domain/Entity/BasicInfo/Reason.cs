using FacilityService.Domain.Events.BasicInfo;

namespace FacilityService.Domain.Entity.BasicInfo;

/// <summary>فهرست‌های داینامیک اطلاعات پایه (دلایل لغو، رد، نوع مستند، ...).</summary>
public class Reason : AggregateRoot
{
    public int Id { get; private set; }
    public ReasonType Type { get; private set; }
    public string Title { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;
    public int SortOrder { get; private set; }

    private Reason() { }

    public Reason(ReasonType type, string title, int sortOrder)
    {
        Type = type;
        Rename(title);
        SortOrder = sortOrder;
    }

    /// <summary>افزودن توسط کاربر پنل (با رویداد). سازندهٔ ساده برای Seed است و رویداد ندارد.</summary>
    public static Reason Create(ReasonType type, string title, int sortOrder, Registrar by, DateTime at)
    {
        var reason = new Reason(type, title, sortOrder);
        reason.Raise(new ReasonCreated(reason.Title, by, at));
        return reason;
    }

    public void Rename(string title)
    {
        title = (title ?? "").Trim();
        if (title.Length is < 3 or > 100) throw new FacilityDomainException("عنوان دلیل باید ۳ تا ۱۰۰ حرف باشد.");
        Title = title;
    }

    public void Update(string title, bool isActive, int sortOrder, Registrar by, DateTime at)
    {
        var before = Title;
        Rename(title);
        IsActive = isActive;
        SortOrder = sortOrder;
        Raise(new ReasonUpdated(Id, before, Title, IsActive, by, at));
    }

    /// <summary>حذف نرم: رکوردهای قدیمی که این دلیل را دارند سالم می‌مانند.</summary>
    public void Deactivate(Registrar by, DateTime at)
    {
        IsActive = false;
        Raise(new ReasonDeactivated(Id, Title, by, at));
    }
}
