using System.Text;
using Microsoft.AspNetCore.Http;

namespace FacilityManagement.Contracts.Common;

public static class FileRules
{
    public const long FiveMb = 5 * 1024 * 1024;
    public const long TenMb = 10 * 1024 * 1024;
    public const long OneKb = 1024;

    public static readonly string[] AgreementExtensions = { ".pdf", ".jpg", ".jpeg", ".png", ".zip" };          // فیلد ۲۲۳
    public static readonly string[] BalanceDocumentExtensions = { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".zip", ".jpg", ".png" };
    public static readonly string[] LetterExtensions = { ".pdf", ".jpg", ".jpeg", ".png" };                      // لغو، حذف پرسنل، تصمیم
    public static readonly string[] PersonnelImportExtensions = { ".xlsx", ".xls", ".csv" };                     // فیلد ۲۴۰

    /// <summary>Content-Typeهای مجاز هر پسوند (FILE-01). مقادیر جایگزینی که مرورگرها روی ویندوز می‌فرستند هم آمده است.</summary>
    private static readonly Dictionary<string, string[]> AllowedContentTypes = new()
    {
        [".pdf"] = new[] { "application/pdf" },
        [".jpg"] = new[] { "image/jpeg", "image/pjpeg" },
        [".jpeg"] = new[] { "image/jpeg", "image/pjpeg" },
        [".png"] = new[] { "image/png" },
        [".zip"] = new[] { "application/zip", "application/x-zip-compressed" },
        [".doc"] = new[] { "application/msword" },
        [".docx"] = new[] { "application/vnd.openxmlformats-officedocument.wordprocessingml.document" },
        [".xls"] = new[] { "application/vnd.ms-excel" },
        [".xlsx"] = new[] { "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" },
        [".csv"] = new[] { "text/csv", "application/vnd.ms-excel", "text/plain" },
    };

    // ── FILE-04: امضای ابتدای فایل (magic bytes) ──
    private static readonly byte[] Pdf = { 0x25, 0x50, 0x44, 0x46, 0x2D };                     // %PDF-
    private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF };
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    private static readonly byte[] Zip = { 0x50, 0x4B, 0x03, 0x04 };                           // PK.. (zip، docx، xlsx)
    private static readonly byte[] Ole = { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 };   // doc، xls قدیمی

    private static readonly Dictionary<string, byte[]> Signatures = new()
    {
        [".pdf"] = Pdf,
        [".jpg"] = Jpeg,
        [".jpeg"] = Jpeg,
        [".png"] = Png,
        [".zip"] = Zip,
        [".docx"] = Zip,
        [".xlsx"] = Zip,
        [".doc"] = Ole,
        [".xls"] = Ole,
    };

    /// <summary>نام‌هایی در PDF که اسکریپت اجرا می‌کنند یا فایل دیگری را جاسازی/باز می‌کنند.</summary>
    private static readonly byte[][] PdfActiveContent =
        new[] { "/JavaScript", "/JS", "/Launch", "/EmbeddedFile" }.Select(Encoding.ASCII.GetBytes).ToArray();

    private static readonly byte[] PdfEof = Encoding.ASCII.GetBytes("%%EOF");

    private const string ContentMismatch = "محتوای فایل با نوع آن همخوانی ندارد.";

    /// <summary>null یعنی معتبر.</summary>
    /// <param name="minSize">کمترین حجم؛ پیش‌فرض ۱ کیلوبایت برای مستندات. فایل CSV چندردیفی کمتر از ۱ کیلوبایت است ← برای بارگذاری پرسنل ۱ بایت.</param>
    public static string? Validate(IFormFile? file, string[] extensions, long max, bool required, long minSize = OneKb)
    {
        if (file is null || file.Length == 0) return required ? "الصاق فایل الزامی است." : null;
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!extensions.Contains(ext)) return $"فرمت فایل مجاز نیست. مجاز: {string.Join("، ", extensions)}";
        var contentType = (file.ContentType ?? "").Split(';')[0].Trim().ToLowerInvariant();
        if (!AllowedContentTypes.TryGetValue(ext, out var types) || !types.Contains(contentType))
            return "نوع فایل با پسوند آن همخوانی ندارد.";
        if (file.Length < Math.Max(1, minSize)) return "فایل خالی یا خیلی کوچک است.";
        if (file.Length > max) return $"حجم فایل نباید بیشتر از {max / (1024 * 1024)} مگابایت باشد.";
        return ValidateContent(file, ext);
    }

    /// <summary>
    /// FILE-04: امضای ابتدای فایل، و برای PDF ساختار و محتوای فعال، و برای CSV نبودِ بایت باینری.
    /// فقط یک بار و فقط رو به جلو خوانده می‌شود (بدون Seek/Position/Length روی جریان)، تکه‌های ۶۴ کیلوبایتی.
    /// هر بار OpenReadStream جریان تازه از ابتدای فایل می‌دهد، پس ذخیرهٔ بعدی (StoreAsync) و خواندن اکسل خراب نمی‌شود.
    /// </summary>
    private static string? ValidateContent(IFormFile file, string ext)
    {
        using var stream = file.OpenReadStream();

        if (ext == ".csv")
            return ContainsNul(stream) ? ContentMismatch : null;

        if (!Signatures.TryGetValue(ext, out var signature)) return ContentMismatch;
        var head = new byte[signature.Length];
        if (ReadFully(stream, head) < head.Length || !head.AsSpan().SequenceEqual((ReadOnlySpan<byte>)signature)) return ContentMismatch;
        if (ext != ".pdf") return null;

        // PDF: ادامهٔ همان جریان. کلمه‌های فعال در کل فایل، و %%EOF در ۱۰۲۴ بایت آخر.
        var overlap = PdfActiveContent.Max(x => x.Length);
        var buffer = new byte[64 * 1024 + overlap];
        head.CopyTo(buffer, 0);
        var kept = head.Length;
        var tail = new byte[1024];
        var tailLength = 0;
        while (true)
        {
            var n = stream.Read(buffer, kept, buffer.Length - kept);
            var span = buffer.AsSpan(0, kept + n);
            foreach (var word in PdfActiveContent)
                if (span.IndexOf((ReadOnlySpan<byte>)word) >= 0)
                    return "فایل PDF حاوی محتوای فعال (اسکریپت یا فایل جاسازی‌شده) است و پذیرفته نمی‌شود.";

            // نگه داشتن ۱۰۲۴ بایت آخرِ خوانده‌شده
            var fresh = buffer.AsSpan(kept, n);
            if (fresh.Length >= tail.Length) { fresh.Slice(fresh.Length - tail.Length).CopyTo(tail); tailLength = tail.Length; }
            else
            {
                var keep = Math.Min(tailLength, tail.Length - fresh.Length);
                tail.AsSpan(tailLength - keep, keep).CopyTo(tail);
                fresh.CopyTo(tail.AsSpan(keep));
                tailLength = keep + fresh.Length;
            }

            if (n == 0) break;
            kept = Math.Min(overlap, span.Length);
            span.Slice(span.Length - kept).CopyTo(buffer);
        }
        // سر فایل (head) هم بخشی از tail است اگر فایل خیلی کوچک باشد؛ %%EOF به‌هرحال در head نیست.
        return tail.AsSpan(0, tailLength).IndexOf((ReadOnlySpan<byte>)PdfEof) >= 0 ? null : "ساختار فایل PDF معتبر نیست.";
    }

    private static int ReadFully(Stream stream, byte[] buffer)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var n = stream.Read(buffer, total, buffer.Length - total);
            if (n == 0) break;
            total += n;
        }
        return total;
    }

    private static bool ContainsNul(Stream stream)
    {
        var buffer = new byte[64 * 1024];
        int n;
        while ((n = stream.Read(buffer, 0, buffer.Length)) > 0)
            if (buffer.AsSpan(0, n).IndexOf((byte)0) >= 0) return true;
        return false;
    }
}
