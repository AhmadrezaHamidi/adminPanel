using System.Text.RegularExpressions;
using OmidBank.BackOffice.Identity.Core.Domain.Applications.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.Common.Text;

namespace OmidBank.BackOffice.Identity.Core.Domain.Applications;

/// <summary>
/// برنامه‌ای (سامانه‌ای) که کاربر پنل برای آن تعریف شده است، مثل <c>facility</c>. <see cref="Name"/> کلید ثابت و یکتا
/// (ApplicationName) است و <see cref="Title"/> نام نمایشی. Application غیرفعال کاربر جدید نمی‌گیرد.
/// </summary>
public partial class Application : AggregateRoot<long>
{
    public const int NameMaxLength = 50;
    public const int TitleMaxLength = 100;

    /// <summary>ApplicationName: حروف کوچک انگلیسی، رقم، نقطه، خط تیره و زیرخط.</summary>
    public string Name { get; private set; } = default!;

    public string Title { get; private set; } = default!;

    public bool IsActive { get; private set; }

    public static Application Register(string? name, string? title, DateTime now) =>
        new()
        {
            Name = NormalizeName(name),
            Title = CleanTitle(title),
            IsActive = true,
            CreatedAt = now,
            ModifiedAt = now
        };

    internal static Application Reconstitute(long id, Guid businessId, string name, string title, bool isActive,
        DateTime createdAt, DateTime modifiedAt) =>
        new()
        {
            Id = id,
            BusinessId = BusinessIds.Require(businessId),
            Name = name,
            Title = title,
            IsActive = isActive,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };

    /// <summary>The key users and other services use; it does not change after registration.</summary>
    public static string NormalizeName(string? name)
    {
        var key = TextRules.Clean(name)?.ToLowerInvariant();
        if (key is null || key.Length > NameMaxLength || !NamePattern().IsMatch(key))
            throw new ApplicationNameInvalidException();
        return key;
    }

    public void ChangeTitle(string? title, DateTime now)
    {
        Title = CleanTitle(title);
        ModifiedAt = now;
    }

    public bool Activate(DateTime now) => SetActive(true, now);

    public bool Deactivate(DateTime now) => SetActive(false, now);

    private bool SetActive(bool active, DateTime now)
    {
        if (IsActive == active)
            return false;

        IsActive = active;
        ModifiedAt = now;
        return true;
    }

    private static string CleanTitle(string? title)
    {
        var text = TextRules.Clean(title);
        if (text is null || text.Length > TitleMaxLength)
            throw new ApplicationTitleInvalidException();
        return text;
    }

    [GeneratedRegex("^[a-z0-9._-]+$")]
    private static partial Regex NamePattern();
}
