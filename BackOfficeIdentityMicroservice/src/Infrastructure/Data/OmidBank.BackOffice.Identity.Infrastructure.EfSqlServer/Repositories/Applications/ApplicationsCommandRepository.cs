using Microsoft.EntityFrameworkCore;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Applications;
using OmidBank.BackOffice.Identity.Core.Domain.Applications;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Applications.MappingProfile;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.Applications;

public class ApplicationsCommandRepository(AppDbContext dbContext) : IApplicationsCommandRepository
{
    public async Task<Application?> RetrieveAsync(Guid businessId, CancellationToken ct = default)
    {
        var entity = await dbContext.Application.FirstOrDefaultAsync(m => m.BusinessId == businessId, ct);
        return entity is null ? null : ApplicationEntityProfile.ToDomain(entity);
    }

    public Task<bool> NameExistsAsync(string applicationName, CancellationToken ct = default) =>
        dbContext.Application.AnyAsync(m => m.ApplicationName == applicationName, ct);

    public async Task InsertAsync(Application application, CancellationToken ct = default) =>
        await dbContext.Application.AddAsync(ApplicationEntityProfile.ToEntity(application), ct);

    public async Task UpdateAsync(Application application, CancellationToken ct = default)
    {
        var entity = await dbContext.Application.FirstOrDefaultAsync(m => m.BusinessId == application.BusinessId, ct);
        if (entity is null)
            return;

        ApplicationEntityProfile.Apply(entity, application);
    }

    public async Task<(IReadOnlyList<Application> Items, int Total)> ListAsync(string? term, bool? isActive, int skip,
        int take, CancellationToken ct = default)
    {
        var query = dbContext.Application.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(term))
        {
            var text = term.Trim();
            query = query.Where(m => m.ApplicationName.Contains(text) || m.Title.Contains(text));
        }
        if (isActive is { } active)
            query = query.Where(m => m.IsActive == active);

        var total = await query.CountAsync(ct);
        var entities = await query.OrderBy(m => m.ApplicationName).Skip(skip).Take(take).ToListAsync(ct);
        return (entities.Select(ApplicationEntityProfile.ToDomain).ToList(), total);
    }
}
