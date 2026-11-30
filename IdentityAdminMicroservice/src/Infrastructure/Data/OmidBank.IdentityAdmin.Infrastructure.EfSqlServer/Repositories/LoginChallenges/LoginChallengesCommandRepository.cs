using Microsoft.EntityFrameworkCore;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.LoginChallenges;
using OmidBank.IdentityAdmin.Core.Domain.LoginChallenges;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Entities.LoginChallenges.MappingProfile;

namespace OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Repositories.LoginChallenges;

public class LoginChallengesCommandRepository(AppDbContext dbContext) : ILoginChallengesCommandRepository
{
    public async Task<LoginChallenge?> RetrieveAsync(Guid tracker, CancellationToken ct = default)
    {
        var entity = await dbContext.LoginChallenge.FirstOrDefaultAsync(m => m.BusinessId == tracker, ct);
        return entity is null ? null : LoginChallengeEntityProfile.ToDomain(entity);
    }

    public async Task InsertAsync(LoginChallenge challenge, CancellationToken ct = default) =>
        await dbContext.LoginChallenge.AddAsync(LoginChallengeEntityProfile.ToEntity(challenge), ct);

    public async Task UpdateAsync(LoginChallenge challenge, CancellationToken ct = default)
    {
        var entity = await dbContext.LoginChallenge.FirstOrDefaultAsync(m => m.BusinessId == challenge.BusinessId, ct);
        if (entity is null)
            return;

        LoginChallengeEntityProfile.Apply(entity, challenge);
    }
}
