using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.Permissions;
using OmidBank.BackOffice.Identity.Core.Domain.Roles.Exceptions;
using OmidBank.Common.Text;

namespace OmidBank.BackOffice.Identity.Core.Domain.Roles;

/// <summary>
/// نقش یا گروه (Aggregate Root): مجموعه‌ای نام‌دار از دسترسی‌ها با یک محدوده داده. کاربران از طریق
/// <see cref="PanelUsers.PanelUser"/> عضو نقش می‌شوند و نقش فقط دسترسی‌هایش را (با شناسه) می‌شناسد.
/// <para>
/// قواعد ثابت: نوع و محدوده بعد از ساخت عوض نمی‌شوند؛ عنوان فارسی اجباری و حداکثر <see cref="TitleMaxLength"/>
/// کاراکتر است؛ اگر عنوان لاتین داده نشود همان عنوان فارسی گذاشته می‌شود.
/// </para>
/// </summary>
public class Role : AggregateRoot<long>
{
    public const int TitleMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    private readonly List<RolePermission> _permissions = [];

    /// <summary>نقش یا گروه.</summary>
    public ERoleKind Kind { get; private set; }

    /// <summary>عنوان فارسی (اجباری).</summary>
    public string PersianTitle { get; private set; } = default!;

    /// <summary>عنوان لاتین؛ اگر خالی باشد برابر عنوان فارسی.</summary>
    public string Title { get; private set; } = default!;

    public string? Description { get; private set; }

    /// <summary>محدوده داده: سراسری، شعبه یا شرکت.</summary>
    public ERoleScope Scope { get; private set; }

    public ERoleStatus Status { get; private set; }

    /// <summary>کاربری که نقش را ساخته؛ برای نقش‌های seed یا منتقل‌شده <c>null</c>.</summary>
    public Guid? CreatedByUserId { get; private set; }

    /// <summary>دسترسی‌های داده‌شده؛ فقط با <see cref="GrantPermissions"/> تغییر می‌کند.</summary>
    public IReadOnlyCollection<RolePermission> Permissions => _permissions;

    public bool IsActive => Status == ERoleStatus.Active;

    private Role()
    {
    }

    /// <summary>ساخت نقش یا گروه؛ نوع یا محدوده نامعتبر خطای دامنه می‌دهد.</summary>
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

    /// <summary>بازسازی از دیتابیس بدون اعتبارسنجی دوباره. Domain fix 10: <c>internal</c> است تا فقط لایه EF و تست‌ها (InternalsVisibleTo) آن را صدا بزنند و لایه Application نتواند قواعد ساخت را دور بزند.</summary>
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

    /// <summary>ویرایش عنوان‌ها و توضیح؛ نوع و محدوده عوض نمی‌شوند.</summary>
    public void Update(string persianTitle, string? title, string? description, DateTime now)
    {
        PersianTitle = NormalizeTitle(persianTitle);
        Title = TextRules.Clean(title) is { } latin ? NormalizeTitle(latin) : PersianTitle;
        Description = TextRules.Optional(description, DescriptionMaxLength, () => new RoleDescriptionTooLongException());
        ModifiedAt = now;
    }

    /// <summary>دسترسی‌ها را دقیقاً با همین مجموعه جایگزین می‌کند (تکراری‌ها یکی می‌شوند). بستن نشست کاربران با لایه Application است.</summary>
    public void GrantPermissions(IReadOnlyCollection<Permission> permissions, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(permissions);

        var wanted = permissions.Select(permission => permission.BusinessId).ToHashSet();
        _permissions.RemoveAll(granted => !wanted.Contains(granted.PermissionId));
        foreach (var permissionId in wanted.Where(id => _permissions.All(granted => granted.PermissionId != id)))
            _permissions.Add(RolePermission.Grant(permissionId));

        ModifiedAt = now;
    }

    /// <summary>آیا این نقش این دسترسی را می‌دهد.</summary>
    public bool Grants(Guid permissionId) => _permissions.Any(granted => granted.PermissionId == permissionId);

    /// <summary>
    /// فعال‌سازی. Domain fix 9: فقط وقتی وضعیت واقعاً عوض شد <c>true</c> برمی‌گرداند؛ تکرار همان وضعیت کاری نمی‌کند
    /// و ModifiedAt عوض نمی‌شود؛ فراخواننده (RoleService.SetActive) بستن نشست اعضا و ذخیره را انجام نمی‌دهد.
    /// </summary>
    public bool Activate(DateTime now)
    {
        if (Status == ERoleStatus.Active)
            return false;

        Status = ERoleStatus.Active;
        ModifiedAt = now;
        return true;
    }

    /// <summary>غیرفعال‌سازی؛ دسترسی‌هایش دیگر اعمال نمی‌شود؛ مثل <see cref="Activate"/>، <c>true</c> فقط وقتی وضعیت واقعاً عوض شد.</summary>
    public bool Deactivate(DateTime now)
    {
        if (Status == ERoleStatus.Inactive)
            return false;

        Status = ERoleStatus.Inactive;
        ModifiedAt = now;
        return true;
    }

    /// <summary>عنوان Trim‌شده؛ خالی یا بلندتر از <see cref="TitleMaxLength"/> خطا می‌دهد.</summary>
    private static string NormalizeTitle(string? title)
    {
        var value = TextRules.Clean(title) ?? throw new RoleTitleRequiredException();
        if (value.Length > TitleMaxLength)
            throw new RoleTitleTooLongException();

        return value;
    }
}
