namespace FacilityManagement.Domain.Entity;

/// <summary>لغو قرارداد شرکت (مدال US-B6)؛ حداکثر یکی برای هر شرکت.</summary>
public partial class CompanyCancellationEntity
{
    public long CompanyId { get; set; }

    public DateOnly CancelDate { get; set; }

    public int ReasonId { get; set; }

    public string ReasonTitle { get; set; } = null!;

    public string Description { get; set; } = null!;

    public long LetterFileId { get; set; }

    public Registrar CancelledBy { get; set; } = null!;

    public DateTime CancelledAt { get; set; }

    public virtual StoredFileEntity LetterFile { get; set; } = null!;
}
