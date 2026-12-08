using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.AccessReviews;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.AccessReviews;

public sealed class OpenAccessReviewCommandValidator : AbstractValidator<OpenAccessReviewCommand>
{
    public OpenAccessReviewCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new OpenAccessReviewRequestValidator());
    }
}
