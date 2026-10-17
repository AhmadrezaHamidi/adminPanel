namespace IdentityService.Application.Contracts.UserManagement;

/// <summary>
/// طرف خواندن ماژول مدیریت کاربران: مستقیم DTO برمی‌گرداند (Projection در Infrastructure).
/// همهٔ متدها صفحه‌بندی و فیلتر را در خود کوئری اعمال می‌کنند (قبل از Count).
/// </summary>
public interface IUserManagementReadRepository
{
    Task<PagedResponse<PermissionListItemDto>> SearchPermissionsAsync(SearchPermissionsQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<PermissionTreeNodeDto>> GetPermissionTreeAsync(string? serviceName, CancellationToken cancellationToken);

    Task<PermissionDetailsDto?> GetPermissionAsync(int id, CancellationToken cancellationToken);

    Task<PagedResponse<RoleListItemDto>> SearchRolesAsync(SearchRolesQuery query, CancellationToken cancellationToken);

    Task<RoleDetailsDto?> GetRoleAsync(int id, PanelRoleKind kind, CancellationToken cancellationToken);

    Task<AccessMatrixDto> GetAccessMatrixAsync(GetAccessMatrixQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<RoleLookupDto>> GetRoleLookupAsync(PanelRoleKind? kind, CancellationToken cancellationToken);

    Task<PagedResponse<PanelUserListItemDto>> SearchPanelUsersAsync(SearchPanelUsersQuery query, CancellationToken cancellationToken);

    Task<PanelUserDetailsDto?> GetPanelUserAsync(int id, CancellationToken cancellationToken);

    Task<PagedResponse<SecurityAuditItemDto>> SearchSecurityAuditAsync(SearchSecurityAuditQuery query, CancellationToken cancellationToken);

    /// <summary>همهٔ منوهای فعال پنل همراه کلید مجوز لازم (برای ساخت منوی کاربر).</summary>
    Task<IReadOnlyList<Authentication.PanelMenuRow>> GetActiveMenuRowsAsync(CancellationToken cancellationToken);
}
