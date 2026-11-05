namespace FacilityManagement.Domain.Services.BasicInfo;

/// <summary>
/// اطلاعات پایه: طرح‌ها، تنظیمات هر طرح، طرح‌های قابل انتخاب و فهرست‌های داینامیک (دلایل).
/// پیاده‌سازی: Infrastructure/Repositories/BasicInfo/SchemeRepository.
/// Queryها با رهگیری EF برمی‌گردند تا Handler روی همان موجودیت قاعده اجرا کند و با IUnitOfWork ذخیره شود.
/// </summary>
public interface ISchemeRepository
{
    IQueryable<SchemeEntity> Schemes { get; }

    IQueryable<SchemeSettingsEntity> Settings { get; }

    IQueryable<SchemePlanEntity> Plans { get; }

    IQueryable<ReasonEntity> Reasons { get; }

    /// <summary>تنظیمات یک طرح همراه طرح‌های قابل انتخابش؛ null اگر تعریف نشده.</summary>
    Task<SchemeSettingsEntity?> GetSettingsAsync(int schemeId, CancellationToken cancellationToken);

    void Add(SchemeEntity scheme);

    void Add(SchemeSettingsEntity settings);

    void Add(ReasonEntity reason);
}
