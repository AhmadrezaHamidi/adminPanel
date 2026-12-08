using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.Common;

/// <summary>
/// Template: بازهٔ اعتبار عمومی (مثلاً دسترسی موقت جانشین، یا عمر یک تأیید). <see cref="Until"/> خالی یعنی بی‌پایان.
/// شروع شامل و پایان ناشامل است: در لحظه <see cref="Until"/> دیگر معتبر نیست.
/// </summary>
public sealed record ValidityPeriod
{
    private ValidityPeriod(DateTime from, DateTime? until)
    {
        From = from;
        Until = until;
    }

    public DateTime From { get; }

    public DateTime? Until { get; }

    /// <summary>پایان باید بعد از شروع باشد؛ وگرنه <see cref="ValidityPeriodInvalidException"/>.</summary>
    public static ValidityPeriod Of(DateTime from, DateTime? until)
    {
        if (until is { } end && end <= from)
            throw new ValidityPeriodInvalidException();

        return new ValidityPeriod(from, until);
    }

    public static ValidityPeriod Forever(DateTime from) => new(from, null);

    public static ValidityPeriod For(DateTime from, TimeSpan length) => Of(from, from.Add(length));

    internal static ValidityPeriod Reconstitute(DateTime from, DateTime? until) => new(from, until);

    public bool IsActiveAt(DateTime now) => now >= From && (Until is null || now < Until);

    public bool HasEndedAt(DateTime now) => Until is { } end && now >= end;
}
