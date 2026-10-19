using IdentityService.Application.Contracts.UserManagement;

namespace IdentityService.Application.Common;

/// <summary>منبع فهرست شعب. ⚠ تصمیم D6 باز است.</summary>
public interface IBranchDirectory
{
    Task<IReadOnlyList<LookupItemDto>> SearchAsync(string? term, CancellationToken cancellationToken);
}

/// <summary>فهرست شرکت‌ها از سرویس Facility.</summary>
public interface ICompanyDirectory
{
    Task<IReadOnlyList<LookupItemDto>> SearchAsync(string? term, CancellationToken cancellationToken);
}

/// <summary>
/// ساخت Person برای کاربر پنل. ⚠ تصمیم D3: فرم سند کد ملی و موبایل ندارد ولی PanelUser.PersonId الزامی و یکتاست
/// و Person.MobileNumber هم یکتاست (UX_Person_MobileNumber). پیاده‌سازی پیش‌فرض یک Person حداقلی می‌سازد:
/// نام از FullName و به‌جای موبایل یک شناسهٔ یکتای «P» + ۱۰ رقم (موبایل واقعی با ۰ شروع می‌شود و با آن تداخل ندارد؛
/// به این شماره پیامکی نمی‌رود). اگر کاربر پنل موبایل واقعی لازم دارد، این کلاس را جایگزین کنید.
/// </summary>
public interface IPanelUserPersonFactory
{
    Domain.Entity.PersonEntity Create(string fullName, DateTime now);
}

public sealed class DefaultPanelUserPersonFactory : IPanelUserPersonFactory
{
    public Domain.Entity.PersonEntity Create(string fullName, DateTime now)
    {
        var parts = fullName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return new Domain.Entity.PersonEntity
        {
            FirstName = parts.ElementAtOrDefault(0),
            LastName = parts.ElementAtOrDefault(1),
            MobileNumber = PlaceholderMobile(),
            NationalCardSeries = string.Empty,
            CreationTime = now,
        };
    }

    /// <summary>«P» + ۱۰ رقم تصادفی؛ هم‌اندازهٔ ستون MobileNumber (VARCHAR(11)).</summary>
    public static string PlaceholderMobile() =>
        "P" + System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 1_000_000_000).ToString("D9") +
        System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 10);
}
