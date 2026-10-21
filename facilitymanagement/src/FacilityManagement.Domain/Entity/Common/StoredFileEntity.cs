namespace FacilityManagement.Domain.Entity;

/// <summary>متادیتای فایل؛ محتوا در فضای ذخیره‌سازی (Minio) با StorageKey.</summary>
public partial class StoredFileEntity
{
    public long Id { get; set; }

    public string FileName { get; set; } = null!;

    public string ContentType { get; set; } = null!;

    public long Size { get; set; }

    public string StorageKey { get; set; } = null!;

    public DateTime UploadedAt { get; set; }

    public string UploadedBy { get; set; } = null!;
}
