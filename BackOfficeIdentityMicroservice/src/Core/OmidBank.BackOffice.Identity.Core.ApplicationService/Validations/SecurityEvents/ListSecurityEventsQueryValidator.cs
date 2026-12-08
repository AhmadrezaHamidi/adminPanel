using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.SecurityEvents;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.SecurityEvents;

public sealed class ListSecurityEventsQueryValidator : AbstractValidator<ListSecurityEventsQuery>
{
    public ListSecurityEventsQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new SecurityEventListRequestValidator());
    }
}
