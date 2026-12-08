using Microsoft.EntityFrameworkCore;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.OtpThrottles;
using OmidBank.BackOffice.Identity.Core.Domain.OtpThrottles;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.OtpThrottles.MappingProfile;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.OtpThrottles;

public class OtpThrottlesCommandRepository(AppDbContext dbContext) : IOtpThrottlesCommandRepository
{
    public async Task<OtpThrottle?> RetrieveAsync(Guid panelUserId, CancellationToken ct = default)
    {
        var entity = await dbContext.OtpThrottle.FirstOrDefaultAsync(m => m.PanelUserId == panelUserId, ct);
        return entity is null ? null : OtpThrottleEntityProfile.ToDomain(entity);
    }

    public async Task InsertAsync(OtpThrottle throttle, CancellationToken ct = default) =>
        await dbContext.OtpThrottle.AddAsync(OtpThrottleEntityProfile.ToEntity(throttle), ct);

    public async Task UpdateAsync(OtpThrottle throttle, CancellationToken ct = default)
    {
        var entity = await dbContext.OtpThrottle.FirstOrDefaultAsync(m => m.BusinessId == throttle.Id, ct);
        if (entity is null)
            return;

        OtpThrottleEntityProfile.Apply(entity, throttle);
    }
}
