using OmidBank.AdminPanel.Core.Domain.Common;
using OmidBank.AdminPanel.Core.Domain.PanelUsers.Exceptions;

namespace OmidBank.AdminPanel.Core.Domain.PanelUsers;

/// <summary>
/// Domain fix 7: کد شعبه. A branch role sees the companies of this branch, so the code is trimmed and checked once,
/// here, instead of as a loose string on <see cref="PanelUser"/>.
/// </summary>
public sealed record BranchCode
{
    public const int MaxLength = 50;

    private BranchCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>Optional field: empty input is <c>null</c>; otherwise trimmed and at most <see cref="MaxLength"/> characters.</summary>
    public static BranchCode? OfOptional(string? value) =>
        TextRules.Optional(value, MaxLength, () => new BranchCodeTooLongException()) is { } code ? new BranchCode(code) : null;

    /// <summary>A value read back from the database, already checked when it was saved.</summary>
    internal static BranchCode Reconstitute(string value) => new(value);

    public override string ToString() => Value;
}
