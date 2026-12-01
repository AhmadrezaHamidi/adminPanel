using OmidBank.Common.Models.Read.Results;
using OmidBank.Common.Requests;

namespace OmidBank.Common.Identity;

public interface IUserAuthenticator
{
    Task<Result<CurrentUserModel>> AuthenticateAsync(
        string mobileNumber,
        string activeToken,
        bool userWithNewMobileNumber,
        CancellationToken cancellationToken);
}
