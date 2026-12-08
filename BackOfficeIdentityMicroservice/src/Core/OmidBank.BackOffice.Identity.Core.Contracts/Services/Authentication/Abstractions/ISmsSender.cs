namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

public interface ISmsSender
{
    /// <summary>Sends the login code; <c>false</c> when the SMS provider refused or did not answer.</summary>
    Task<bool> SendLoginCodeAsync(string mobile, string code, CancellationToken ct);
}
