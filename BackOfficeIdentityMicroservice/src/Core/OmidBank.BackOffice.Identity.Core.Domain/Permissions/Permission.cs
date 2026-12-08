using System.Text.RegularExpressions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.Permissions.Exceptions;
using OmidBank.Common.Text;

namespace OmidBank.BackOffice.Identity.Core.Domain.Permissions;

/// <summary>
/// دسترسی (Aggregate Root؛ تب «مدیریت دسترسی‌ها»، جایگزین PanelMenu قدیمی): کوچک‌ترین واحد مجوز.
/// <see cref="Key"/> (مثل <c>admin.users.read</c>) چیزی است که endpoint می‌خواهد؛ بقیه فیلدها آیتم منوی پنل را توصیف می‌کنند.
/// <para>
/// قواعد ثابت: درخت دسترسی‌ها حلقه ندارد؛ این کلاس فقط «والد = خودش» را رد می‌کند و حلقه‌های بلندتر
/// (A→B→A) را <c>IPermissionHierarchyPolicy</c> (Domain fix 6) بررسی می‌کند.
/// </para>
/// </summary>
public partial class Permission : AggregateRoot<long>
{
    public const int KeyMaxLength = 100;
    public const int TitleMaxLength = 100;
    public const int EnTitleMaxLength = 100;
    public const int UrlMaxLength = 200;
    public const int IconNameMaxLength = 50;
    public const int DescriptionMaxLength = 500;

    /// <summary>کلید endpoint: حروف لاتین، رقم و <c>. _ : -</c>. گره صرفاً منویی (والدِ چند زیرمنو) می‌تواند کلید نداشته باشد.</summary>
    public string? Key { get; private set; }

    /// <summary>عنوان فارسی منو (اجباری).</summary>
    public string Title { get; private set; } = default!;

    /// <summary>عنوان لاتین.</summary>
    public string? EnTitle { get; private set; }

    /// <summary>مسیر صفحه در فرانت.</summary>
    public string? Url { get; private set; }

    /// <summary>نام آیکون منو.</summary>
    public string? IconName { get; private set; }

    /// <summary>BusinessId دسترسی والد در درخت منو؛ ریشه <c>null</c>.</summary>
    public Guid? ParentId { get; private set; }

    public string? Description { get; private set; }

    /// <summary>دسترسی داخلی به نقش داده می‌شود ولی به شکل آیتم منو در پنل نمایش داده نمی‌شود.</summary>
    public bool IsInternal { get; private set; }

    public EPermissionStatus Status { get; private set; }

    public bool IsActive => Status == EPermissionStatus.Active;

    private Permission()
    {
    }

    /// <summary>ساخت دسترسی؛ حلقه در درخت پیش از این با <c>IPermissionHierarchyPolicy</c> بررسی می‌شود.</summary>
    public static Permission Register(
        string? key,
        string title,
        string? enTitle,
        string? url,
        string? iconName,
        Guid? parentId,
        string? description,
        bool isInternal,
        bool isActive,
        DateTime now)
    {
        var permission = new Permission
        {
            IsInternal = isInternal,
            Status = isActive ? EPermissionStatus.Active : EPermissionStatus.Inactive,
            CreatedAt = now,
            ModifiedAt = now
        };
        permission.Apply(key, title, enTitle, url, iconName, parentId, description);
        return permission;
    }

    /// <summary>بازسازی از دیتابیس بدون اعتبارسنجی دوباره. Domain fix 10: <c>internal</c> است تا فقط لایه EF و تست‌ها (InternalsVisibleTo) آن را صدا بزنند و لایه Application نتواند قواعد ساخت را دور بزند.</summary>
    internal static Permission Reconstitute(
        long id,
        Guid businessId,
        string? key,
        string title,
        string? enTitle,
        string? url,
        string? iconName,
        Guid? parentId,
        string? description,
        bool isInternal,
        EPermissionStatus status,
        DateTime createdAt,
        DateTime modifiedAt) =>
        new()
        {
            Id = id,
            BusinessId = BusinessIds.Require(businessId),
            Key = key,
            Title = title,
            EnTitle = enTitle,
            Url = url,
            IconName = iconName,
            ParentId = parentId,
            Description = description,
            IsInternal = isInternal,
            Status = status,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };

    /// <summary>ویرایش همه فیلدها؛ والد جدید نباید خود دسترسی یا یکی از نوادگانش باشد.</summary>
    public void Update(
        string? key,
        string title,
        string? enTitle,
        string? url,
        string? iconName,
        Guid? parentId,
        string? description,
        DateTime now)
    {
        Apply(key, title, enTitle, url, iconName, parentId, description);
        ModifiedAt = now;
    }

    /// <summary>
    /// فعال‌سازی. Domain fix 9: فقط وقتی وضعیت واقعاً عوض شد <c>true</c> برمی‌گرداند؛ تکرار همان وضعیت کاری نمی‌کند،
    /// ModifiedAt عوض نمی‌شود و فراخواننده چیزی ذخیره نمی‌کند.
    /// </summary>
    public bool Activate(DateTime now)
    {
        if (Status == EPermissionStatus.Active)
            return false;

        Status = EPermissionStatus.Active;
        ModifiedAt = now;
        return true;
    }

    /// <summary>غیرفعال‌سازی؛ حتی اگر به نقشی داده شده باشد اعمال نمی‌شود؛ مثل <see cref="Activate"/>، <c>true</c> فقط وقتی وضعیت واقعاً عوض شد.</summary>
    public bool Deactivate(DateTime now)
    {
        if (Status == EPermissionStatus.Inactive)
            return false;

        Status = EPermissionStatus.Inactive;
        ModifiedAt = now;
        return true;
    }

    /// <summary>کلید Trim‌شده یا <c>null</c> برای خالی؛ کلید بلند یا با کاراکتر غیرمجاز <see cref="PermissionKeyInvalidException"/>.</summary>
    public static string? NormalizeKey(string? key)
    {
        var value = TextRules.Clean(key);
        if (value is null)
            return null;

        if (value.Length > KeyMaxLength || !KeyPattern().IsMatch(value))
            throw new PermissionKeyInvalidException();

        return value;
    }

    /// <summary>اعتبارسنجی و اعمال فیلدها؛ والد برابر خودِ دسترسی <see cref="PermissionParentSelfException"/> می‌دهد.</summary>
    private void Apply(
        string? key,
        string title,
        string? enTitle,
        string? url,
        string? iconName,
        Guid? parentId,
        string? description)
    {
        if (parentId is { } parent && parent == BusinessId)
            throw new PermissionParentSelfException();

        Key = NormalizeKey(key);
        Title = TextRules.Clean(title) ?? throw new PermissionTitleRequiredException();
        if (Title.Length > TitleMaxLength)
            throw new PermissionTitleTooLongException();

        EnTitle = TextRules.Optional(enTitle, EnTitleMaxLength, () => new PermissionFieldTooLongException());
        Url = TextRules.Optional(url, UrlMaxLength, () => new PermissionFieldTooLongException());
        IconName = TextRules.Optional(iconName, IconNameMaxLength, () => new PermissionFieldTooLongException());
        ParentId = parentId is null ? null : BusinessIds.Require(parentId.Value);
        Description = TextRules.Optional(description, DescriptionMaxLength, () => new PermissionDescriptionTooLongException());
    }

    [GeneratedRegex("^[A-Za-z0-9._:-]+$")]
    private static partial Regex KeyPattern();
}
