using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.SecurityEvents;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.SecurityEvents;

public sealed class ListSecurityEventsQueryValidator : AbstractValidator<ListSecurityEventsQuery>
{
    public ListSecurityEventsQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new SecurityEventListRequestValidator());
    }
}
