using System.ComponentModel.DataAnnotations;

namespace OmidBank.AdminPanel.Client;

/// <summary>
/// بخش «AdminPanel» در appsettings. <see cref="SigningKey"/> همان Jwt:SigningKey سرویس AdminPanel است و از Secret
/// خوانده می‌شود، نه از appsettings.json.
/// </summary>
public sealed class AdminPanelAuthOptions
{
    public const string SectionName = "AdminPanel";

    /// <summary>آدرس داخلی AdminPanel (مثلاً http://admin-panel:8080)، نه آدرس Gateway.</summary>
    [Required, Url]
    public string BaseUrl { get; set; } = string.Empty;

    public string AccessPath { get; set; } = "api/v1/panel-access/me";

    [Required]
    public string Issuer { get; set; } = "OmidBank.AdminPanel";

    [Required]
    public string Audience { get; set; } = "OmidBank.Panel";

    /// <summary>کلید HMAC-SHA256، حداقل ۳۲ بایت.</summary>
    [Required, MinLength(32)]
    public string SigningKey { get; set; } = string.Empty;

    [Range(0, 300)]
    public int ClockSkewSeconds { get; set; } = 30;

    /// <summary>
    /// عمر کش نتیجهٔ AdminPanel در Redis (L2). بیشترین تأخیر اعمال خروج یا تغییر دسترسی، وقتی پیام لغو نشست نرسد.
    /// </summary>
    [Range(1, 300)]
    public int CacheSeconds { get; set; } = 30;

    /// <summary>عمر کش در حافظهٔ همین نمونه (L1)؛ کوتاه‌تر از <see cref="CacheSeconds"/>.</summary>
    [Range(1, 60)]
    public int LocalCacheSeconds { get; set; } = 5;

    /// <summary>کانال Redis برای پیام «نشست‌های این کاربر بسته شد» (بدنه = شناسه کاربر). خالی = خاموش.</summary>
    public string? RevocationChannel { get; set; } = "admin-panel:sessions:revoked";

    /// <summary>نام کوکی توکن در AdminPanel (PanelTokenCookie.Name).</summary>
    public string CookieName { get; set; } = "AdminPanel.Token";
}
