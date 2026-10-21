namespace FacilityManagement.Domain.Services.Common;

/// <summary>متادیتای فایل‌ها (محتوا در Minio). پیاده‌سازی: Infrastructure/Repositories/Common/StoredFileRepository.</summary>
public interface IStoredFileRepository
{
    IQueryable<StoredFileEntity> Files { get; }

    void Add(StoredFileEntity file);

    void Remove(StoredFileEntity file);
}
