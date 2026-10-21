namespace FacilityManagement.Contracts.Common;

/// <summary>
/// پاسخ همهٔ سرویس‌های دانلود و خروجی: لینک موقت فایل (Minio presigned URL)، نه محتوای فایل.
/// فرانت همین Url را باز می‌کند؛ لینک بعد از ExpiresAt دیگر کار نمی‌کند و باید دوباره گرفته شود.
/// مجوز و دامنهٔ کاربر قبل از ساختن لینک در سرویس بررسی شده است.
/// </summary>
public sealed record FileLinkDto(string Url, string FileName, string ContentType, DateTime ExpiresAt);
