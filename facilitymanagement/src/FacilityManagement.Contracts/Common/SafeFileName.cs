using System.Globalization;
using System.Text;

namespace FacilityManagement.Contracts.Common;

/// <summary>
/// نام اصلی فایل کاربر فقط برای نمایش و نام دانلود نگه داشته می‌شود (کلید ذخیره‌سازی همیشه GUID است).
/// این‌جا نام تمیز می‌شود: بدون مسیر (/ و \)، بدون کاراکتر کنترلی و کاراکترهای جهت‌دهی (مثل U+202E)،
/// بدون &lt;&gt;:"|?* و با طول محدود؛ پسوند حفظ می‌شود. نیم‌فاصله (U+200C) فارسی حذف نمی‌شود.
/// </summary>
public static class SafeFileName
{
    /// <summary>ستون FileName در دیتابیس ۲۶۰ حرف است؛ کمتر نگه می‌داریم.</summary>
    public const int MaxLength = 200;

    private const string Fallback = "file";
    private const string Forbidden = "<>:\"/\\|?*";

    public static string Of(string? fileName)
    {
        // روی لینوکس Path.GetFileName بک‌اسلش را جداکننده نمی‌داند، پس اول یکسان می‌شود.
        var name = Path.GetFileName((fileName ?? "").Replace('\\', '/'));

        var sb = new StringBuilder(name.Length);
        foreach (var ch in name)
        {
            if (char.IsControl(ch) || Forbidden.IndexOf(ch) >= 0) continue;
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.Format && ch != '‌') continue;
            sb.Append(char.IsWhiteSpace(ch) ? ' ' : ch);
        }
        name = string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));

        var ext = Path.GetExtension(name);
        if (ext.Length > 16 || ext.Contains(' ')) ext = "";
        var stem = name[..^ext.Length].Trim('.', ' ');
        if (stem.Length == 0) stem = Fallback;
        if (stem.Length + ext.Length > MaxLength)
        {
            stem = stem[..(MaxLength - ext.Length)];
            // نصف‌کردن جفت سروگیت (مثلاً ایموجی) رشتهٔ نامعتبر می‌سازد.
            if (char.IsHighSurrogate(stem[^1])) stem = stem[..^1];
            stem = stem.TrimEnd('.', ' ');
        }
        return stem + ext;
    }
}
