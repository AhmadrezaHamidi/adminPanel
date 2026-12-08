using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Request;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.AccessReviews;

/// <summary>QA ENV-08: a huge DurationDays overflowed DateTime (500); a review lasts 1 to 365 days.</summary>
public sealed class OpenAccessReviewRequestValidator : AbstractValidator<OpenAccessReviewRequest>
{
    public const int MaxDurationDays = 365;

    public OpenAccessReviewRequestValidator()
    {
        RuleFor(x => x.DurationDays).InclusiveBetween(1, MaxDurationDays);
    }
}
