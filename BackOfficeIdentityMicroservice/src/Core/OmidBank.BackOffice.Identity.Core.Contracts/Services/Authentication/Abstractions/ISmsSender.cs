namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

public interface ISmsSender
{
    /// <summary>Sends the login code; <c>false</c> when the SMS provider refused or did not answer.</summary>
    Task<bool> SendLoginCodeAsync(string mobile, string code, CancellationToken ct);

    /// <summary>Sends a free-text notice (login, password change, security alert); <c>false</c> when it was not sent.</summary>
    Task<bool> SendNoticeAsync(string mobile, string message, CancellationToken ct);
}
