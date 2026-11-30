using OmidBank.IdentityAdmin.Core.Domain.LoginThrottles;

namespace OmidBank.IdentityAdmin.Core.Contracts.DAL.LoginThrottles;

public interface ILoginThrottlesCommandRepository
{
    Task<LoginThrottle?> RetrieveAsync(string normalizedUserName, CancellationToken ct = default);

    Task InsertAsync(LoginThrottle throttle, CancellationToken ct = default);

    Task UpdateAsync(LoginThrottle throttle, CancellationToken ct = default);
}
