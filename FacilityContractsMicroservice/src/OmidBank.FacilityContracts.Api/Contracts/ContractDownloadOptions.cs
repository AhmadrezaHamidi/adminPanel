using System.ComponentModel.DataAnnotations;

namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>تنظیمات FacilityContracts در appsettings.</summary>
public sealed class ContractDownloadOptions
{
    public const string SectionName = "FacilityContracts";

    /// <summary>فقط Development/تست: منبع دادهٔ نمونه.</summary>
    public bool UseSampleSource { get; set; }

    /// <summary>حداکثر قرارداد در یک zip «دانلود همه».</summary>
    [Range(1, 500)]
    public int MaxFilesPerArchive { get; set; } = 50;

    /// <summary>حداکثر مجموع حجم فایل‌ها در یک zip (بایت).</summary>
    [Range(1, long.MaxValue)]
    public long MaxArchiveBytes { get; set; } = 100L * 1024 * 1024;

    /// <summary>حداکثر دانلود (تکی یا zip) هر کاربر در دقیقه.</summary>
    [Range(1, 10_000)]
    public int DownloadsPerMinute { get; set; } = 30;
}
