using IdentityService.Domain.Entity;

namespace IdentityService.Domain.IRepositories;

public interface IPermissionRepository : IBaseRepository
{
    Task<PermissionEntity?> GetForUpdateAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PermissionEntity>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);
}
