namespace OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

/// <summary>
/// فیلدهای قابل ویرایش فرم «تعریف کاربر» که هویتی نیستند (کد ملی و موبایل جدا و پس از استعلام شاهکار تغییر می‌کنند).
/// اعتبارسنجی این فیلدها داخل <see cref="PanelUser"/> انجام می‌شود.
/// </summary>
public sealed record PanelUserDetails(
    string? FullName,
    string? Email,
    string? UserCode,
    string? BranchCode,
    string? BranchName);
