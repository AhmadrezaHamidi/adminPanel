namespace FacilityManagement.Contracts.Common;

/// <summary>
/// پاسخ همهٔ سرویس‌های دانلود و خروجی: خود محتوای فایل (از Minio خوانده می‌شود)، نه لینک.
/// کنترلر آن را با FileOrError به‌صورت فایل برمی‌گرداند (Content-Type و Content-Disposition با نام فایل)، نه JSON.
/// مجوز و دامنهٔ کاربر قبل از خواندن فایل در سرویس بررسی شده است.
/// </summary>
public sealed record FileContentDto(Stream Content, string FileName, string ContentType);
