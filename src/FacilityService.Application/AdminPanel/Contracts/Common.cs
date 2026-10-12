using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;

namespace FacilityService.Application.AdminPanel.Contracts;

// ─────────────────────────────────────────────────────────────────────────────
// قراردادهای مشترک پنل Facility (طرح نگین میثاق).
// قاعده‌ها مثل Identity:
//   - Id از مسیر و فایل‌ها از فرم با [JsonIgnore, BindNever] پر می‌شوند؛ کاربر جاری در Command نیست (IFacilityCurrentUser).
//   - مبالغ ریال و long؛ تاریخ‌ها DateOnly میلادی (فرانت شمسی نشان می‌دهد و تبدیل می‌کند) ⚠ اگر API شمسی می‌گیرد عوض کن.
//   - اعتبارسنجی‌ها از «جدول مشخصات فنی ورودی‌های پنل نگین میثاق» (شمارهٔ فیلد در توضیح).
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>فایل آپلودی که کنترلر از IFormFile می‌سازد (همان الگوی UploadExcelCommand).</summary>
public sealed record FileUpload(byte[] Content, string FileName, string ContentType)
{
    public long Length => Content.LongLength;
}

/// <summary>فایل ذخیره‌شده برای نمایش.</summary>
public sealed record StoredFileDto(long Id, string FileName, long Size, DateTime UploadedAt, string UploadedBy);

/// <summary>پایهٔ Queryهای صفحه‌بندی‌شده.</summary>
public abstract record FacilityPagedQuery<TResponse> : FacilityService.Application.Common.FacilityBaseQuery<TResponse>
{
    [StringLength(50)] public string? Term { get; init; }
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 20;
}

public sealed record FacilityPagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

public sealed record FacilityLookupItemDto(string Id, string Title);

/// <summary>«ثبت‌کننده» (نام و کد کاربر + نام و کد شعبه) — نمونهٔ پنل روی شرکت و درخواست نشان می‌دهد.</summary>
public sealed record RegistrarDto(int PanelUserId, string UserName, string? UserCode, string? BranchName, string? BranchCode);

/// <summary>تصمیم تأیید/رد گروهی یا تکی.</summary>
public enum DecisionType : byte { Approve = 1, Reject = 2 }

/// <summary>انواع فهرست‌های داینامیک اطلاعات پایه.</summary>
public enum ReasonType : byte
{
    /// <summary>دلایل لغو قرارداد شرکت</summary>
    ContractCancel = 1,
    /// <summary>دلایل رد درخواست وام (تأیید اعتبارات و مدیر شرکت)</summary>
    LoanReject = 2,
    /// <summary>دلایل عدم اعطای تسهیلات غیرحضوری (مرحلهٔ پس از تأیید)</summary>
    RemoteGrantDenied = 3,
    /// <summary>دلایل لغو درخواست وام (قاعدهٔ فرایندی ۸)</summary>
    LoanCancel = 4,
    /// <summary>دلایل رد پرسنل معرفی‌شده</summary>
    PersonnelReject = 5,
    /// <summary>نوع مستند میانگین موجودی (فیلد ۲۶۱: تصویر بنکو، نامه، ...)</summary>
    DocumentType = 6,
}

public static class FileRules
{
    public const long FiveMb = 5 * 1024 * 1024;
    public const long TenMb = 10 * 1024 * 1024;
    public const long OneKb = 1024;

    public static readonly string[] AgreementExtensions = [".pdf", ".jpg", ".jpeg", ".png", ".zip"];          // فیلد ۲۲۳
    public static readonly string[] BalanceDocumentExtensions = [".pdf", ".doc", ".docx", ".xls", ".xlsx", ".zip", ".jpg", ".png"];
    public static readonly string[] LetterExtensions = [".pdf", ".jpg", ".jpeg", ".png"];                      // لغو، حذف پرسنل، تصمیم
    public static readonly string[] PersonnelImportExtensions = [".xlsx", ".xls", ".csv"];                     // فیلد ۲۴۰

    /// <summary>null یعنی معتبر.</summary>
    public static string? Validate(FileUpload? file, string[] extensions, long max, bool required)
    {
        if (file is null) return required ? "الصاق فایل الزامی است." : null;
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!extensions.Contains(ext)) return $"فرمت فایل مجاز نیست. مجاز: {string.Join("، ", extensions)}";
        if (file.Length < OneKb) return "فایل خالی یا خیلی کوچک است.";
        if (file.Length > max) return $"حجم فایل نباید بیشتر از {max / (1024 * 1024)} مگابایت باشد.";
        return null;
    }
}
