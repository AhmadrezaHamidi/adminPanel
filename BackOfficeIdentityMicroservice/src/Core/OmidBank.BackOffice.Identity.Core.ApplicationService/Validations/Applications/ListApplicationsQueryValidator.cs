using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Applications;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Applications;

public sealed class ListApplicationsQueryValidator : AbstractValidator<ListApplicationsQuery>
{
    public ListApplicationsQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ApplicationListRequestValidator());
    }
}
