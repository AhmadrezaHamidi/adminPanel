namespace OmidBank.IdentityAdmin.Core.Domain.Common;

internal static class TextRules
{
    /// <summary>Trimmed text, or <c>null</c> for empty input.</summary>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Trimmed optional text no longer than <paramref name="maxLength"/>; otherwise <paramref name="tooLong"/>.</summary>
    public static string? Optional(string? value, int maxLength, Func<Exception> tooLong)
    {
        var text = Clean(value);
        if (text is not null && text.Length > maxLength)
            throw tooLong();

        return text;
    }
}
