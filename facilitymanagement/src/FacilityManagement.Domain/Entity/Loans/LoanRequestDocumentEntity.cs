namespace FacilityManagement.Domain.Entity;

/// <summary>پیوست تصمیم (مصوبه) روی درخواست؛ یک فایل می‌تواند پیوست چند درخواست گروهی باشد.</summary>
public partial class LoanRequestDocumentEntity
{
    public long RequestId { get; set; }

    public long FileId { get; set; }

    public virtual StoredFileEntity File { get; set; } = null!;
}
