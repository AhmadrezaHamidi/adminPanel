using Microsoft.EntityFrameworkCore;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelUsers.MappingProfile;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Persistence;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.PanelUsers;

public class PanelUsersCommandRepository(AppDbContext dbContext, AggregateTracker tracker) : IPanelUsersCommandRepository
{
    public async Task<PanelUser?> RetrieveAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await dbContext.PanelUser.FirstOrDefaultAsync(m => m.BusinessId == id, ct);
        return entity is null ? null : PanelUserEntityProfile.ToDomain(entity);
    }

    public async Task<PanelUser?> RetrieveByUserNameAsync(string userName, CancellationToken ct = default)
    {
        var normalized = UserName.Normalize(userName);
        var entity = await dbContext.PanelUser.FirstOrDefaultAsync(m => m.NormalizedUserName == normalized, ct);
        return entity is null ? null : PanelUserEntityProfile.ToDomain(entity);
    }

    public async Task<IReadOnlyList<PanelUser>> RetrieveByUserNamesAsync(IReadOnlyCollection<string> userNames, CancellationToken ct = default)
    {
        var normalized = userNames.Select(UserName.Normalize).Distinct().ToList();
        var entities = await dbContext.PanelUser.Where(m => normalized.Contains(m.NormalizedUserName)).ToListAsync(ct);
        return entities.Select(PanelUserEntityProfile.ToDomain).ToList();
    }

    public async Task<IReadOnlyList<PanelUser>> RetrieveMembersAsync(Guid roleId, CancellationToken ct = default)
    {
        var entities = await dbContext.PanelUser.Where(m => m.Roles.Any(r => r.RoleId == roleId)).ToListAsync(ct);
        return entities.Select(PanelUserEntityProfile.ToDomain).ToList();
    }

    public Task<bool> UserNameExistsAsync(string userName, Guid? exceptId = null, CancellationToken ct = default)
    {
        var normalized = UserName.Normalize(userName);
        return Except(dbContext.PanelUser.Where(m => m.NormalizedUserName == normalized), exceptId).AnyAsync(ct);
    }

    public Task<bool> MobileExistsAsync(string mobile, Guid? exceptId = null, CancellationToken ct = default) =>
        Except(dbContext.PanelUser.Where(m => m.Mobile == mobile), exceptId).AnyAsync(ct);

    public Task<bool> NationalCodeExistsAsync(string nationalCode, Guid? exceptId = null, CancellationToken ct = default) =>
        Except(dbContext.PanelUser.Where(m => m.NationalCode == nationalCode), exceptId).AnyAsync(ct);

    public async Task InsertAsync(PanelUser user, CancellationToken ct = default)
    {
        tracker.Track(user);
        await dbContext.PanelUser.AddAsync(PanelUserEntityProfile.ToEntity(user), ct);
    }

    public async Task UpdateAsync(PanelUser user, CancellationToken ct = default)
    {
        tracker.Track(user);
        var entity = await dbContext.PanelUser.FirstOrDefaultAsync(m => m.BusinessId == user.BusinessId, ct);
        if (entity is null)
            return;

        PanelUserEntityProfile.Apply(entity, user);
    }

    private static IQueryable<Entities.PanelUsers.PanelUserEntity> Except(
        IQueryable<Entities.PanelUsers.PanelUserEntity> query,
        Guid? exceptId) =>
        exceptId is { } id ? query.Where(m => m.BusinessId != id) : query;

    public async Task<IReadOnlyList<PanelUser>> RetrieveDormantAsync(DateTime lastSeenBefore, int take, CancellationToken ct = default)
    {
        var entities = await dbContext.PanelUser
            .Where(m => m.Status == (int)EPanelUserStatus.Active && (m.LastLoginAt ?? m.CreatedAt) <= lastSeenBefore)
            .OrderBy(m => m.Id)
            .Take(take)
            .ToListAsync(ct);
        return entities.Select(PanelUserEntityProfile.ToDomain).ToList();
    }
}
