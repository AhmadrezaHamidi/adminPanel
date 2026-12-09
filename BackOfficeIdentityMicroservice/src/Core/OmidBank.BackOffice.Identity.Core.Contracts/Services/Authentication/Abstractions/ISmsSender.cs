namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

public interface ISmsSender
{
    /// <summary>Sends the login code; <c>false</c> when the SMS provider refused or did not answer.</summary>
    Task<bool> SendLoginCodeAsync(string mobile, string code, CancellationToken ct);

    /// <summary>Sends the temporary password an admin reset or a new user got; the admin never sees it.</summary>
    Task<bool> SendTemporaryPasswordAsync(string mobile, string password, CancellationToken ct);
}
