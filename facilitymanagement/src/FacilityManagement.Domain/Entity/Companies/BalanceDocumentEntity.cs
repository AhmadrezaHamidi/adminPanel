namespace FacilityManagement.Domain.Entity;

/// <summary>مستند میانگین موجودی (US-B5).</summary>
public partial class BalanceDocumentEntity
{
    public long Id { get; set; }

    public long CompanyId { get; set; }

    public string? Month { get; set; }

    public int DocumentTypeId { get; set; }

    public string? Description { get; set; }

    public long FileId { get; set; }

    public virtual StoredFileEntity File { get; set; } = null!;
}
