namespace FacilityManagement.Domain.Entity;

/// <summary>طرح کلان (نگین میثاق، شجره طیبه، هم‌پیمان، ...) — فیلد ۲۰۶. حذف نرم با IsActive.</summary>
public partial class SchemeEntity
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public string Title { get; set; } = null!;

    public bool IsActive { get; set; } = true;
}
