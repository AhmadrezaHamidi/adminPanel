using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.Common;

/// <summary>
/// QA BRN-04/USR-14: names and codes are shown in the panel and in other services; HTML markup in them (a stored XSS
/// waiting for one careless frontend) is refused at the source. Only &lt; and &gt; are refused, so Persian text,
/// digits and punctuation stay allowed.
/// </summary>
public static class PlainText
{
    public static string? Ensure(string? value) =>
        value is not null && value.AsSpan().IndexOfAny('<', '>') >= 0 ? throw new TextMarkupNotAllowedException() : value;
}
