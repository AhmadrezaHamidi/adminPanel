using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.Validations.Common;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Request;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.SecurityEvents;

public sealed class SecurityEventListRequestValidator : AbstractValidator<SecurityEventListRequest>
{
    public SecurityEventListRequestValidator()
    {
        Include(new PagedRequestValidator());
        RuleFor(x => x.Type).IsInEnum().When(x => x.Type is not null);
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).When(x => x.From is not null && x.To is not null);
    }
}
