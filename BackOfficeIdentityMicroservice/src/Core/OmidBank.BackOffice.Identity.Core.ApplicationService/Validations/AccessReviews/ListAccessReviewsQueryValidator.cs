using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.AccessReviews;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.AccessReviews;

public sealed class ListAccessReviewsQueryValidator : AbstractValidator<ListAccessReviewsQuery>
{
    public ListAccessReviewsQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new AccessReviewListRequestValidator());
    }
}
