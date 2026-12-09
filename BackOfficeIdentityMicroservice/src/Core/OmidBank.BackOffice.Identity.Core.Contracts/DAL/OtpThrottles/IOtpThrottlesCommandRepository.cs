using OmidBank.BackOffice.Identity.Core.Domain.OtpThrottles;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.OtpThrottles;

public interface IOtpThrottlesCommandRepository
{
    Task<OtpThrottle?> RetrieveAsync(Guid panelUserId, CancellationToken ct = default);

    Task InsertAsync(OtpThrottle throttle, CancellationToken ct = default);

    Task UpdateAsync(OtpThrottle throttle, CancellationToken ct = default);
}
