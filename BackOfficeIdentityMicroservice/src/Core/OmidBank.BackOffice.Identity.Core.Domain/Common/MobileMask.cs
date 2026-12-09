namespace OmidBank.BackOffice.Identity.Core.Domain.Common;

/// <summary>Hides a mobile number except its last 4 digits (<c>***1234</c>) for logs, security events and SMS text.</summary>
public static class MobileMask
{
    public static string Of(string? mobile) =>
        mobile is { Length: > 4 } ? $"***{mobile[^4..]}" : "***";

    /// <summary>Only the last 4 digits (<c>1234</c>), for texts that already carry their own <c>***</c>.</summary>
    public static string LastDigits(string? mobile) =>
        mobile is { Length: > 4 } ? mobile[^4..] : string.Empty;
}
