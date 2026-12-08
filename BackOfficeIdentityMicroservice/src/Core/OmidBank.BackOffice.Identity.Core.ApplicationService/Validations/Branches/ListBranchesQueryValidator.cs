using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Branches;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Branches;

public sealed class ListBranchesQueryValidator : AbstractValidator<ListBranchesQuery>
{
    public ListBranchesQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new BranchListRequestValidator());
    }
}
