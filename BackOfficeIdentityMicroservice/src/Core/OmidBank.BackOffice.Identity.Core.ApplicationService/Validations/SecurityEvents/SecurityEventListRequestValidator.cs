using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.Common.Validations;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.SecurityEvents;

public sealed class SecurityEventListRequestValidator : AbstractValidator<SecurityEventListRequest>
{
    public SecurityEventListRequestValidator()
    {
        Include(new PagedRequestValidator());
        RuleFor(x => x.Type).IsInEnum().When(x => x.Type is not null);
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).When(x => x.From is not null && x.To is not null);
    }
}
