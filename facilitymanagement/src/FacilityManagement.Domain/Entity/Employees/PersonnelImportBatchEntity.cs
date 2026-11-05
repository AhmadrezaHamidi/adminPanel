namespace FacilityManagement.Domain.Entity;

/// <summary>نتیجهٔ بارگذاری گروهی (US-E2) برای GET Personnel/Import/{id}.</summary>
public partial class PersonnelImportBatchEntity
{
    public long Id { get; set; }

    public long CompanyId { get; set; }

    public string FileName { get; set; } = null!;

    public int TotalRows { get; set; }

    public int Accepted { get; set; }

    public int Rejected { get; set; }

    /// <summary>خطاها به‌صورت JSON: [{row, column, message}]</summary>
    public string ErrorsJson { get; set; } = "[]";

    public Registrar Registrar { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
}
