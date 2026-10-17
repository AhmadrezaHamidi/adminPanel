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
/// ساخت Person برای کاربر پنل. ⚠ تصمیم D3: فرم سند کد ملی و موبایل ندارد ولی PanelUser.PersonId الزامی است.
/// پیاده‌سازی پیش‌فرض یک Person حداقلی (نام از FullName، موبایل و سری کارت ملی خالی) می‌سازد.
/// ⚠ اگر Person.MobileNumber در دیتابیس اصلی ایندکس یکتا دارد، از کاربر دوم به بعد خطا می‌دهد؛ قبل از استقرار چک شود.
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
            MobileNumber = string.Empty,
            NationalCardSeries = string.Empty,   // در Person اصلی غیر null است
            CreationTime = now,
        };
    }
}
