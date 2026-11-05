namespace FacilityManagement.Domain.Entity;

/// <summary>طرح‌های تفاهم‌نامهٔ شرکت (جدول واسط شرکت ↔ طرح).</summary>
public partial class CompanyPlanEntity
{
    public long CompanyId { get; set; }

    public int PlanId { get; set; }
}
