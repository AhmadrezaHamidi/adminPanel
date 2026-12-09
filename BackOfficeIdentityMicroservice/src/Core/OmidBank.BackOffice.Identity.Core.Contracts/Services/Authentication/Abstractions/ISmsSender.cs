namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

public interface ISmsSender
{
    /// <summary>Sends the login code; <c>false</c> when the SMS provider refused or did not answer.</summary>
    Task<bool> SendLoginCodeAsync(string mobile, string code, CancellationToken ct);

    /// <summary>Sends a ready-made notice text (security notices such as «mobile changed»); <c>false</c> when the provider refused or did not answer.</summary>
    Task<bool> SendNoticeAsync(string mobile, string message, CancellationToken ct);
}
