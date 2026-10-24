namespace FacilityManagement.Domain.Entity;

/// <summary>
/// همزمانی خوش‌بینانه: Version با هر تغییر یک واحد زیاد می‌شود (VersionRules.Bump) و EF آن را Concurrency Token می‌گیرد.
/// RowVersion در API همین عدد به‌صورت رشته است (روی SQL Server و SQLite یکسان کار می‌کند).
/// </summary>
public abstract class VersionedEntity : DomainEntity
{
    public int Version { get; set; } = 1;

    /// <summary>همان Version برای API؛ ستون نیست.</summary>
    public string RowVersion => Version.ToString();
}
