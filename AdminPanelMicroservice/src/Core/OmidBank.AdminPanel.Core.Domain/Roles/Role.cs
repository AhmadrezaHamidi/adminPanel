using OmidBank.AdminPanel.Core.Domain.Common;
using OmidBank.AdminPanel.Core.Domain.Permissions;
using OmidBank.AdminPanel.Core.Domain.Roles.Exceptions;

namespace OmidBank.AdminPanel.Core.Domain.Roles;

/// <summary>
/// نقش یا گروه: a named set of permissions with a data scope. Users join a role through
/// <see cref="PanelUsers.PanelUser"/>; the role only knows its permissions (by id).
/// </summary>
public class Role : AggregateRoot<long>
{
    public const int TitleMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    private readonly List<RolePermission> _permissions = [];

    public ERoleKind Kind { get; private set; }

    public string PersianTitle { get; private set; } = default!;

    public string Title { get; private set; } = default!;

    public string? Description { get; private set; }

    public ERoleScope Scope { get; private set; }

    public ERoleStatus Status { get; private set; }

    /// <summary>The panel user who created the role; <c>null</c> for seeded or migrated roles.</summary>
    public Guid? CreatedByUserId { get; private set; }

    public IReadOnlyCollection<RolePermission> Permissions => _permissions;

    public bool IsActive => Status == ERoleStatus.Active;

    private Role()
    {
    }

    public static Role Register(
        ERoleKind kind,
        string persianTitle,
        string? title,
        string? description,
        ERoleScope scope,
        bool isActive,
        Guid? createdByUserId,
        DateTime now)
    {
        if (!Enum.IsDefined(kind))
            throw new RoleKindInvalidException();
        if (!Enum.IsDefined(scope))
            throw new RoleScopeInvalidException();

        var persian = NormalizeTitle(persianTitle);
        var role = new Role
        {
            Kind = kind,
            PersianTitle = persian,
            Title = TextRules.Clean(title) is { } latin ? NormalizeTitle(latin) : persian,
            Description = TextRules.Optional(description, DescriptionMaxLength, () => new RoleDescriptionTooLongException()),
            Scope = scope,
            Status = isActive ? ERoleStatus.Active : ERoleStatus.Inactive,
            CreatedByUserId = createdByUserId is null ? null : BusinessIds.Require(createdByUserId.Value),
            CreatedAt = now,
            ModifiedAt = now
        };
        return role;
    }

    internal static Role Reconstitute(
        long id,
        Guid businessId,
        ERoleKind kind,
        string persianTitle,
        string title,
        string? description,
        ERoleScope scope,
        ERoleStatus status,
        Guid? createdByUserId,
        DateTime createdAt,
        DateTime modifiedAt,
        IEnumerable<RolePermission> permissions)
    {
        ArgumentNullException.ThrowIfNull(permissions);

        var role = new Role
        {
            Id = id,
            BusinessId = BusinessIds.Require(businessId),
            Kind = kind,
            PersianTitle = persianTitle,
            Title = title,
            Description = description,
            Scope = scope,
            Status = status,
            CreatedByUserId = createdByUserId,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };
        role._permissions.AddRange(permissions);
        return role;
    }

    public void Update(string persianTitle, string? title, string? description, DateTime now)
    {
        PersianTitle = NormalizeTitle(persianTitle);
        Title = TextRules.Clean(title) is { } latin ? NormalizeTitle(latin) : PersianTitle;
        Description = TextRules.Optional(description, DescriptionMaxLength, () => new RoleDescriptionTooLongException());
        ModifiedAt = now;
    }

    /// <summary>Replaces the granted permissions with exactly this set.</summary>
    public void GrantPermissions(IReadOnlyCollection<Permission> permissions, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(permissions);

        var wanted = permissions.Select(permission => permission.BusinessId).ToHashSet();
        _permissions.RemoveAll(granted => !wanted.Contains(granted.PermissionId));
        foreach (var permissionId in wanted.Where(id => _permissions.All(granted => granted.PermissionId != id)))
            _permissions.Add(RolePermission.Grant(permissionId));

        ModifiedAt = now;
    }

    public bool Grants(Guid permissionId) => _permissions.Any(granted => granted.PermissionId == permissionId);

    /// <summary>
    /// Domain fix 9: <c>true</c> only when the status really changed; the same status again is a no-op, so the caller
    /// skips the security event, ending sessions and ModifiedAt.
    /// </summary>
    public bool Activate(DateTime now)
    {
        if (Status == ERoleStatus.Active)
            return false;

        Status = ERoleStatus.Active;
        ModifiedAt = now;
        return true;
    }

    public bool Deactivate(DateTime now)
    {
        if (Status == ERoleStatus.Inactive)
            return false;

        Status = ERoleStatus.Inactive;
        ModifiedAt = now;
        return true;
    }

    private static string NormalizeTitle(string? title)
    {
        var value = TextRules.Clean(title) ?? throw new RoleTitleRequiredException();
        if (value.Length > TitleMaxLength)
            throw new RoleTitleTooLongException();

        return value;
    }
}
