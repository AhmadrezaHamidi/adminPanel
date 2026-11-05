namespace FacilityManagement.Domain.Entity;

/// <summary>US-E3: وضعیت‌های پرسنل با تاریخ و ساعت.</summary>
public partial class PersonnelHistoryEntity
{
    public long Id { get; set; }

    public long PersonnelId { get; set; }

    public PersonnelStatus? From { get; set; }

    public PersonnelStatus To { get; set; }

    public string? Reason { get; set; }

    public string? Description { get; set; }

    public Registrar By { get; set; } = null!;

    public DateTime At { get; set; }
}
