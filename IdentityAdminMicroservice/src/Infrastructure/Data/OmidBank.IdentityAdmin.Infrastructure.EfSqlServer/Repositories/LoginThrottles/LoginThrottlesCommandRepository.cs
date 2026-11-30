using Microsoft.EntityFrameworkCore;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.LoginThrottles;
using OmidBank.IdentityAdmin.Core.Domain.LoginThrottles;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Entities.LoginThrottles.MappingProfile;

namespace OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Repositories.LoginThrottles;

public class LoginThrottlesCommandRepository(AppDbContext dbContext) : ILoginThrottlesCommandRepository
{
    public async Task<LoginThrottle?> RetrieveAsync(string normalizedUserName, CancellationToken ct = default)
    {
        var entity = await dbContext.LoginThrottle.FirstOrDefaultAsync(m => m.UserName == normalizedUserName, ct);
        return entity is null ? null : LoginThrottleEntityProfile.ToDomain(entity);
    }

    public async Task InsertAsync(LoginThrottle throttle, CancellationToken ct = default) =>
        await dbContext.LoginThrottle.AddAsync(LoginThrottleEntityProfile.ToEntity(throttle), ct);

    public async Task UpdateAsync(LoginThrottle throttle, CancellationToken ct = default)
    {
        var entity = await dbContext.LoginThrottle.FirstOrDefaultAsync(m => m.BusinessId == throttle.BusinessId, ct);
        if (entity is null)
            return;

        LoginThrottleEntityProfile.Apply(entity, throttle);
    }
}
