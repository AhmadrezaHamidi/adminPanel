using OmidBank.AdminPanel.Core.Domain.Common;
using OmidBank.AdminPanel.Core.Domain.PanelUsers.Exceptions;

namespace OmidBank.AdminPanel.Core.Domain.PanelUsers;

/// <summary>
/// Domain fix 7: شناسهٔ شرکت در Facility. A company role sees only this company, so the id is trimmed and checked
/// once, here, instead of as a loose string on <see cref="PanelUser"/>.
/// </summary>
public sealed record CompanyId
{
    public const int MaxLength = 50;

    private CompanyId(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>Optional field: empty input is <c>null</c>; otherwise trimmed and at most <see cref="MaxLength"/> characters.</summary>
    public static CompanyId? OfOptional(string? value) =>
        TextRules.Optional(value, MaxLength, () => new CompanyIdTooLongException()) is { } id ? new CompanyId(id) : null;

    /// <summary>A value read back from the database, already checked when it was saved.</summary>
    internal static CompanyId Reconstitute(string value) => new(value);

    public override string ToString() => Value;
}
