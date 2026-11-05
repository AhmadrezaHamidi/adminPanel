namespace FacilityManagement.Domain.Rules;

/// <summary>قاعده‌های نتیجهٔ بارگذاری گروهی پرسنل (PersonnelImportBatchEntity، US-E2).</summary>
public static class PersonnelImportRules
{
    public static PersonnelImportBatchEntity Create(long companyId, string fileName, Registrar by, DateTime at) => new PersonnelImportBatchEntity
    {
        CompanyId = companyId,
        FileName = fileName,
        Registrar = by,
        CreatedAt = at,
    };

    /// <param name="errorsJson">خطای هر ردیف: [{row, column, message}]</param>
    public static void Complete(this PersonnelImportBatchEntity batch, int total, int accepted, string errorsJson)
    {
        batch.TotalRows = total;
        batch.Accepted = accepted;
        batch.Rejected = total - accepted;
        batch.ErrorsJson = errorsJson;
    }
}
