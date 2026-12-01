using FluentValidation;
using OmidBank.Common.Requests;

namespace OmidBank.Common.Validations;

/// <summary>Paging rules every list request includes.</summary>
public sealed class PagedRequestValidator : AbstractValidator<PagedRequest>
{
    public PagedRequestValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PagedRequest.MaxPageSize);
        RuleFor(x => x.Term).MaximumLength(100);
    }
}
