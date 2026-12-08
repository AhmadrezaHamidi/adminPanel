using Microsoft.EntityFrameworkCore;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Roles.MappingProfile;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.Roles;

public class RolesCommandRepository(AppDbContext dbContext) : IRolesCommandRepository
{
    public async Task<Role?> RetrieveAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await dbContext.Role.FirstOrDefaultAsync(m => m.BusinessId == id, ct);
        return entity is null ? null : RoleEntityProfile.ToDomain(entity);
    }

    public async Task<IReadOnlyList<Role>> RetrieveManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return [];

        var entities = await dbContext.Role.Where(m => ids.Contains(m.BusinessId)).ToListAsync(ct);
        return entities.Select(RoleEntityProfile.ToDomain).ToList();
    }

    public Task<bool> TitleExistsAsync(ERoleKind kind, string persianTitle, Guid? exceptId = null, CancellationToken ct = default)
    {
        var query = dbContext.Role.Where(m => m.Kind == (int)kind && m.PersianTitle == persianTitle);
        if (exceptId is { } id)
            query = query.Where(m => m.BusinessId != id);

        return query.AnyAsync(ct);
    }

    public async Task InsertAsync(Role role, CancellationToken ct = default) =>
        await dbContext.Role.AddAsync(RoleEntityProfile.ToEntity(role), ct);

    public async Task UpdateAsync(Role role, CancellationToken ct = default)
    {
        var entity = await dbContext.Role.FirstOrDefaultAsync(m => m.BusinessId == role.BusinessId, ct);
        if (entity is null)
            return;

        RoleEntityProfile.Apply(entity, role);
    }
}
