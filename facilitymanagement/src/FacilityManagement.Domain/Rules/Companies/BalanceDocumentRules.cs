namespace FacilityManagement.Domain.Rules;

/// <summary>مستند میانگین موجودی (BalanceDocumentEntity، US-B5).</summary>
public static class BalanceDocumentRules
{
    public static BalanceDocumentEntity Create(long companyId, string? month, int documentTypeId, string? description, StoredFileEntity file) =>
        new BalanceDocumentEntity
        {
            CompanyId = companyId,
            Month = month,
            DocumentTypeId = documentTypeId,
            Description = description,
            File = file,
        };
}
