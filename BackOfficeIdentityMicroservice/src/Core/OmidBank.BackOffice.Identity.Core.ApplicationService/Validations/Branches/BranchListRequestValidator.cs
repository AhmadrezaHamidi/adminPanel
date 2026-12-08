using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Request;
using OmidBank.Common.Validations;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Branches;

/// <summary>QA PAG-branches: Page &gt;= 1, PageSize 1..200, Term &lt;= 100 like the other lists.</summary>
public sealed class BranchListRequestValidator : AbstractValidator<BranchListRequest>
{
    public BranchListRequestValidator()
    {
        Include(new PagedRequestValidator());
    }
}
