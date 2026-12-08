using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;

/// <summary>Password expiry (section <c>Password</c>).</summary>
public sealed class PasswordOptions
{
    public const string SectionName = "Password";

    /// <summary>Days a password stays valid; after that the login asks for a new one. 0 or empty = never expires.</summary>
    public int? MaxAgeDays { get; set; } = 90;

    public PasswordPolicy ToPolicy() =>
        new(MaxAgeDays is int days && days > 0 ? TimeSpan.FromDays(days) : null);
}
