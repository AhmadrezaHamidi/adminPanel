namespace FacilityManagement.Contracts.Services.Storage;

/// <summary>
/// محتوای فایل‌ها (Minio). متادیتا در جدول Files است. محتوا همیشه Stream است و هیچ‌جا byte[] جابه‌جا نمی‌شود؛
/// دانلود با لینک موقت (presigned URL) انجام می‌شود تا فایل از سرویس عبور نکند.
/// پیاده‌سازی: Infrastructure/Services/Storage (Minio؛ در توسعه بدون Minio، دیسک محلی).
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
