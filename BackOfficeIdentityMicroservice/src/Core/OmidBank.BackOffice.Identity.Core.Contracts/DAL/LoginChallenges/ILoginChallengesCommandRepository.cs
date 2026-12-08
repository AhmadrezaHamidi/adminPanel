using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.LoginChallenges;

public interface ILoginChallengesCommandRepository
{
    /// <summary>By the <c>otpTracker</c> the client got (the challenge's business id).</summary>
    Task<LoginChallenge?> RetrieveAsync(Guid tracker, CancellationToken ct = default);

    Task InsertAsync(LoginChallenge challenge, CancellationToken ct = default);

    Task UpdateAsync(LoginChallenge challenge, CancellationToken ct = default);
}
