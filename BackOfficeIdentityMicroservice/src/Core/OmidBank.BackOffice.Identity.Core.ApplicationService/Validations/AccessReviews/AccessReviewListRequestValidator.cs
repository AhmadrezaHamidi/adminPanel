using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Request;
using OmidBank.Common.Validations;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.AccessReviews;

/// <summary>QA PAG-access-reviews: Page &gt;= 1, PageSize 1..200, Term &lt;= 100 like the other lists.</summary>
public sealed class AccessReviewListRequestValidator : AbstractValidator<AccessReviewListRequest>
{
    public AccessReviewListRequestValidator()
    {
        Include(new PagedRequestValidator());
    }
}
