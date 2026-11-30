using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Models;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Abstractions;

/// <summary>Signs the access token (JWT). Whether it still works is decided by its <c>PanelSession</c>.</summary>
public interface IAccessTokenIssuer
{
    IssuedToken Issue(PanelUser user, TimeSpan lifetime, DateTime now);

    /// <summary>The user id of a token with a valid signature and lifetime; <c>null</c> otherwise.</summary>
    Guid? ReadUserId(string token);
}
