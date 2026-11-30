using System.Text.RegularExpressions;
using OmidBank.IdentityAdmin.Core.Domain.Common.Exceptions;

namespace OmidBank.IdentityAdmin.Core.Domain.Common;

public sealed partial record Email
{
    public const int MaxLength = 100;

    private Email(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>Optional field: empty input is <c>null</c>, anything else must look like an address.</summary>
    public static Email? OfOptional(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var email = value.Trim();
        if (email.Length > MaxLength || !Pattern().IsMatch(email))
            throw new EmailInvalidException();

        return new Email(email);
    }

    public static Email Reconstitute(string value) => new(value);

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex Pattern();
}
