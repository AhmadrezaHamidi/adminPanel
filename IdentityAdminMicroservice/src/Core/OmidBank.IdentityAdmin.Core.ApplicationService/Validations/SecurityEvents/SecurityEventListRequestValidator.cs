using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Common;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Request;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.SecurityEvents;

public sealed class SecurityEventListRequestValidator : AbstractValidator<SecurityEventListRequest>
{
    public SecurityEventListRequestValidator()
    {
        Include(new PagedRequestValidator());
        RuleFor(x => x.Type).IsInEnum().When(x => x.Type is not null);
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).When(x => x.From is not null && x.To is not null);
    }
}
