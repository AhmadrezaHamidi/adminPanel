using IdentityService.Domain.Entity;

namespace IdentityService.Domain.IRepositories;

/// <summary>
/// نوشتن نقش/گروه (طرف Command). خواندن برای نمایش از IUserManagementReadRepository است.
/// اسم جدا از IRoleRepository فعلی تا با آن تداخل نکند.
/// </summary>
public interface IPanelRoleRepository : IBaseRepository
{
    /// <summary>Tracked، همراه RolePermissions و PanelUserRoles.</summary>
    Task<RoleEntity?> GetForUpdateAsync(int id, int kind, CancellationToken cancellationToken);

    /// <summary>همراه RolePermissions.Permission (برای انتساب و ضد ارتقا).</summary>
    Task<IReadOnlyList<RoleEntity>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);

    Task<bool> TitleExistsAsync(int kind, string title, int? excludeId, CancellationToken cancellationToken);

    Task AddAsync(RoleEntity role, CancellationToken cancellationToken);
}
