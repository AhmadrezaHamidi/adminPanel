using System.ComponentModel.DataAnnotations;

namespace OmidBank.BackOffice.Identity.Client;

/// <summary>
/// بخش «BackOfficeIdentity» در appsettings. ورود Session-based است: کلید امضا یا JWT وجود ندارد؛ هر نشست را خود BackOfficeIdentity
/// (GET panel-access/me) تأیید می‌کند.
/// </summary>
public sealed class BackOfficeIdentityAuthOptions
{
    public const string SectionName = "BackOfficeIdentity";

    /// <summary>آدرس داخلی BackOfficeIdentity (مثلاً http://backoffice-identity:8080)، نه آدرس Gateway.</summary>
    [Required, Url]
    public string BaseUrl { get; set; } = string.Empty;

    public string AccessPath { get; set; } = "api/v1/panel-access/me";

    /// <summary>
    /// عمر کش نتیجهٔ BackOfficeIdentity در Redis (L2). بیشترین تأخیر اعمال خروج یا تغییر دسترسی، وقتی پیام لغو نشست نرسد.
    /// </summary>
    [Range(1, 300)]
    public int CacheSeconds { get; set; } = 30;

    /// <summary>عمر کش در حافظهٔ همین نمونه (L1)؛ کوتاه‌تر از <see cref="CacheSeconds"/>.</summary>
    [Range(1, 60)]
    public int LocalCacheSeconds { get; set; } = 5;

    /// <summary>کانال Redis برای پیام «نشست‌های این کاربر بسته شد» (بدنه = شناسه کاربر). خالی = خاموش.</summary>
    public string? RevocationChannel { get; set; } = "admin-panel:sessions:revoked";

    /// <summary>نام کوکی نشست در BackOfficeIdentity (PanelSessionCookies.SessionName).</summary>
    public string CookieName { get; set; } = "__Host-AdminPanel.Sid";

    /// <summary>نام کوکی CSRF در BackOfficeIdentity (PanelSessionCookies.CsrfName).</summary>
    public string CsrfCookieName { get; set; } = "__Host-AdminPanel.Csrf";

    /// <summary>هدری که Frontend مقدار کوکی CSRF را در POST/PUT/PATCH/DELETE در آن می‌فرستد.</summary>
    public string CsrfHeaderName { get; set; } = "X-CSRF-Token";
}
