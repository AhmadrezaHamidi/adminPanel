using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.SecurityEvents;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.SecurityEvents;

public sealed class ListSecurityEventsQueryValidator : AbstractValidator<ListSecurityEventsQuery>
{
    public ListSecurityEventsQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new SecurityEventListRequestValidator());
    }
}
