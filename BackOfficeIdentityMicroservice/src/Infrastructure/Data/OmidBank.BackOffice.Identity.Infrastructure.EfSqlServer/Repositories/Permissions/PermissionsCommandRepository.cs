using Microsoft.EntityFrameworkCore;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Domain.Permissions;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Permissions.MappingProfile;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.Permissions;

public class PermissionsCommandRepository(AppDbContext dbContext) : IPermissionsCommandRepository
{
    public async Task<Permission?> RetrieveAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await dbContext.Permission.FirstOrDefaultAsync(m => m.BusinessId == id, ct);
        return entity is null ? null : PermissionEntityProfile.ToDomain(entity);
    }

    public async Task<IReadOnlyList<Permission>> RetrieveManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return [];

        var entities = await dbContext.Permission.Where(m => ids.Contains(m.BusinessId)).ToListAsync(ct);
        return entities.Select(PermissionEntityProfile.ToDomain).ToList();
    }

    public Task<bool> TitleExistsAsync(string title, Guid? exceptId = null, CancellationToken ct = default)
    {
        var query = dbContext.Permission.Where(m => m.Title == title);
        if (exceptId is { } id)
            query = query.Where(m => m.BusinessId != id);

        return query.AnyAsync(ct);
    }

    public Task<bool> KeyExistsAsync(string key, Guid? exceptId = null, CancellationToken ct = default)
    {
        var query = dbContext.Permission.Where(m => m.Key == key);
        if (exceptId is { } id)
            query = query.Where(m => m.BusinessId != id);

        return query.AnyAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, Guid?>> RetrieveParentsAsync(CancellationToken ct = default) =>
        await dbContext.Permission.AsNoTracking()
            .Select(m => new { m.BusinessId, m.ParentId })
            .ToDictionaryAsync(m => m.BusinessId, m => m.ParentId, ct);

    public async Task InsertAsync(Permission permission, CancellationToken ct = default) =>
        await dbContext.Permission.AddAsync(PermissionEntityProfile.ToEntity(permission), ct);

    public async Task UpdateAsync(Permission permission, CancellationToken ct = default)
    {
        var entity = await dbContext.Permission.FirstOrDefaultAsync(m => m.BusinessId == permission.BusinessId, ct);
        if (entity is null)
            return;

        PermissionEntityProfile.Apply(entity, permission);
    }
}
