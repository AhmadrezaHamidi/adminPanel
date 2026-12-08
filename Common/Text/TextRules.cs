namespace OmidBank.Common.Text;

/// <summary>Shared rules for optional domain text fields.</summary>
public static class TextRules
{
    /// <summary>The trimmed text, or <c>null</c> for empty or whitespace input.</summary>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>The trimmed optional text when it is at most <paramref name="maxLength"/> long; otherwise throws <paramref name="tooLong"/>.</summary>
    public static string? Optional(string? value, int maxLength, Func<Exception> tooLong)
    {
        var text = Clean(value);
        if (text is not null && text.Length > maxLength)
            throw tooLong();

        return text;
    }
}
