namespace FacilityManagement.Domain.Rules;

/// <summary>همزمانی خوش‌بینانهٔ موجودیت‌های نسخه‌دار (شرکت، پرسنل، درخواست وام، تنظیمات طرح).</summary>
public static class VersionRules
{
    /// <summary>هر تغییر نسخه را یک واحد بالا می‌برد؛ ذخیرهٔ هم‌زمان دوم با DbUpdateConcurrencyException رد می‌شود.</summary>
    public static void Bump(this VersionedEntity entity) => entity.Version++;

    /// <summary>rowVersion فرستاده‌شده با نسخهٔ فعلی یکی نیست ← 409.</summary>
    public static void EnsureRowVersion(this VersionedEntity entity, string? rowVersion)
    {
        if (rowVersion != entity.RowVersion) throw FacilityDomainException.Conflict();
    }
}
