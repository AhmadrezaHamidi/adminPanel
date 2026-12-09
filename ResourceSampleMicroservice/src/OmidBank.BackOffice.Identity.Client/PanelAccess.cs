namespace OmidBank.BackOffice.Identity.Client;

/// <summary>محدودهٔ داده (همان ERoleScope در BackOfficeIdentity).</summary>
public enum PanelScope
{
    Global = 0,
    Branch = 1,
    Company = 2
}

/// <summary>
/// پاسخ BackOfficeIdentity برای GET api/v1/panel-access/me (فقط فیلدهایی که سرویس‌ها لازم دارند).
/// <see cref="Keys"/> وقتی <see cref="MustChangePassword"/> است خالی است. <see cref="SessionExpiresInSeconds"/>: چند ثانیه تا
/// پایان مطلق نشست (Login:SessionLifetimeHours)؛ کش بعد از آن این جواب را به کار نمی‌برد. <c>null</c> = نسخهٔ قدیمی BackOfficeIdentity.
/// </summary>
public sealed record PanelAccess(
    Guid UserId,
    Guid SessionId,
    string UserName,
    string? FullName,
    string? BranchCode,
    PanelScope ScopeType,
    string? ScopeId,
    IReadOnlyList<string> Keys,
    bool MustChangePassword,
    int? SessionExpiresInSeconds = null);

/// <summary>
/// آنچه در کش می‌ماند: یا دسترسی، یا «رد شد» (نشست بسته یا نامعتبر در BackOfficeIdentity). <see cref="CreatedAt"/> برای
/// کنار گذاشتن مدخل‌های ساخته‌شده پیش از پیام لغو نشست است.
/// </summary>
public sealed record CachedAccess(PanelAccess? Access, DateTimeOffset CreatedAt = default)
{
    public static readonly CachedAccess Denied = new((PanelAccess?)null);
}

/// <summary>BackOfficeIdentity در دسترس نیست (Timeout، 5xx، Circuit باز). نتیجه کش نمی‌شود و درخواست 503 می‌گیرد.</summary>
public sealed class BackOfficeIdentityUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
