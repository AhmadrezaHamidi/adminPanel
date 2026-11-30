using System.Text.RegularExpressions;
using OmidBank.IdentityAdmin.Core.Domain.Common;
using OmidBank.IdentityAdmin.Core.Domain.Permissions.Exceptions;

namespace OmidBank.IdentityAdmin.Core.Domain.Permissions;

/// <summary>
/// دسترسی (tab «مدیریت دسترسی‌ها», formerly PanelMenu): the atomic permission. <see cref="Key"/> (e.g.
/// <c>admin.users.read</c>) is what an endpoint asks for; the rest describes the menu item the panel shows.
/// </summary>
public partial class Permission : AggregateRoot<long>
{
    public const int KeyMaxLength = 100;
    public const int TitleMaxLength = 100;
    public const int EnTitleMaxLength = 100;
    public const int UrlMaxLength = 200;
    public const int IconNameMaxLength = 50;
    public const int DescriptionMaxLength = 500;

    /// <summary>Endpoint key. A pure menu node (a parent with children) can have none.</summary>
    public string? Key { get; private set; }

    public string Title { get; private set; } = default!;

    public string? EnTitle { get; private set; }

    public string? Url { get; private set; }

    public string? IconName { get; private set; }

    public Guid? ParentId { get; private set; }

    public string? Description { get; private set; }

    /// <summary>Internal permissions are granted to roles but not shown as panel menu items.</summary>
    public bool IsInternal { get; private set; }

    public EPermissionStatus Status { get; private set; }

    public bool IsActive => Status == EPermissionStatus.Active;

    private Permission()
    {
    }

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

    public static Permission Reconstitute(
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

    public void Activate(DateTime now)
    {
        Status = EPermissionStatus.Active;
        ModifiedAt = now;
    }

    public void Deactivate(DateTime now)
    {
        Status = EPermissionStatus.Inactive;
        ModifiedAt = now;
    }

    public static string? NormalizeKey(string? key)
    {
        var value = TextRules.Clean(key);
        if (value is null)
            return null;

        if (value.Length > KeyMaxLength || !KeyPattern().IsMatch(value))
            throw new PermissionKeyInvalidException();

        return value;
    }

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
