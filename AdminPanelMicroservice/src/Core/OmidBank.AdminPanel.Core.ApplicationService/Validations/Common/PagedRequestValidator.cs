using FluentValidation;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Request;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Common;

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
