using System.Security.Cryptography;
using System.Text;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.Common;

/// <summary>
/// اثر انگشت دستگاه (پنتست WSTG-SESS-07): نشست و مرحله دوم ورود به دستگاهی تعلق دارند که آن‌ها را شروع کرده.
/// مقدار، SHA-256 هگزِ User-Agent است (Facility مقدار مرورگر را در هدر <c>X-Client-User-Agent</c> می‌فرستد).
/// <para>
/// Domain fix 11 (عمداً همین‌طور مانده): User-Agent عمومی و قابل کپی است، پس اثبات دستگاه نیست؛ فقط جلوی کار کردن
/// مستقیم توکن دزدیده‌شده در مرورگر دیگر را می‌گیرد. راز اصلی همان توکن است (کوکی HttpOnly که فقط به شکل
/// <see cref="PanelSessions.TokenHash"/> ذخیره می‌شود). IP اضافه نشده چون در شبکه موبایل و اداری وسط نشست عوض
/// می‌شود. اتصال قوی‌تر (کوکی دستگاه یا جفت کلید) به تغییر Facility و فرانت نیاز دارد و تغییر جداگانه‌ای است.
/// </para>
/// </summary>
public sealed record DeviceFingerprint
{
    public const int Length = 64;

    private DeviceFingerprint(string value)
    {
        Value = value;
    }

    /// <summary>۶۴ کاراکتر هگز.</summary>
    public string Value { get; }

    /// <summary>از User-Agent درخواست؛ User-Agent خالی هم یک اثر انگشت ثابت می‌دهد.</summary>
    public static DeviceFingerprint FromUserAgent(string? userAgent) =>
        new(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(userAgent ?? string.Empty))));

    /// <summary>بازسازی از دیتابیس؛ فقط طول ۶۴ بررسی می‌شود. Domain fix 10: <c>internal</c> برای لایه EF و تست‌ها.</summary>
    internal static DeviceFingerprint Reconstitute(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length != Length)
            throw new DeviceFingerprintInvalidException();

        return new DeviceFingerprint(value);
    }

    public override string ToString() => Value;
}
