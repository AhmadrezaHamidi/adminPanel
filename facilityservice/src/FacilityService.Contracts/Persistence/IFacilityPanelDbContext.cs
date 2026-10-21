using Microsoft.EntityFrameworkCore;

namespace FacilityService.Contracts.Persistence;

/// <summary>
/// دسترسی Handlerهای پنل به دیتابیس Facility. پیاده‌سازی: FacilityService.Infrastructure.AdminPanel.FacilityPanelDbContext
/// (یا DbContext فعلی پروژه که این DbSetها را اضافه کند). هر Handler فقط یک SaveChanges دارد ← هر Command اتمیک است
/// (قاعدهٔ ۳: تصمیم گروهی همه یا هیچ).
/// </summary>
public interface IFacilityPanelDbContext
{
    DbSet<Scheme> Schemes { get; }
    DbSet<SchemeSettings> SchemeSettings { get; }
    DbSet<SchemePlan> SchemePlans { get; }
    DbSet<Reason> Reasons { get; }
    DbSet<StoredFile> Files { get; }
    DbSet<Company> Companies { get; }
    DbSet<BalanceDocument> BalanceDocuments { get; }
    DbSet<Personnel> Personnel { get; }
    DbSet<PersonnelImportBatch> PersonnelImports { get; }
    DbSet<LoanBatch> LoanBatches { get; }
    DbSet<LoanRequest> LoanRequests { get; }
    DbSet<ChangeLog> ChangeLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// محتوای فایل‌ها (Minio). متادیتا در جدول Files است. محتوا همیشه Stream است و هیچ‌جا byte[] جابه‌جا نمی‌شود؛
/// دانلود با لینک موقت (presigned URL) انجام می‌شود تا فایل از سرویس عبور نکند.
/// </summary>
public interface IFacilityFileStorage
{
    /// <param name="folder">زیرپوشهٔ اختیاری (مثلاً exports برای خروجی‌های موقت که با Lifecycle باکت پاک می‌شوند)</param>
    /// <returns>کلید ذخیره‌سازی</returns>
    Task<string> PutAsync(string fileName, string contentType, Stream content, long size, CancellationToken ct, string? folder = null);

    /// <summary>لینک موقت دانلود؛ null اگر فایل وجود نداشته باشد. fileName نامی است که مرورگر با آن ذخیره می‌کند.</summary>
    Task<string?> GetDownloadUrlAsync(string storageKey, string fileName, string contentType, TimeSpan expiry, CancellationToken ct);

    /// <summary>خواندن محتوا داخل سرویس (مثلاً تست‌ها)؛ null اگر نباشد. فراخوان Stream را Dispose می‌کند.</summary>
    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct);
}
