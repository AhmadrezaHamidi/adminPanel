namespace FacilityManagement.Domain.Entity;

/// <summary>میانگین موجودی یک ماه شمسی سال قرارداد (US-B4).</summary>
public partial class MonthlyBalanceEntity
{
    public long CompanyId { get; set; }

    /// <summary>ماه شمسی «1405/07»</summary>
    public string Month { get; set; } = null!;

    public long Amount { get; set; }

    public Registrar EditedBy { get; set; } = null!;

    public DateTime EditedAt { get; set; }
}
