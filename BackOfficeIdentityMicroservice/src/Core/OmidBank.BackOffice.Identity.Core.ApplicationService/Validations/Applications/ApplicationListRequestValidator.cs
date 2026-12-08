using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Applications.Request;
using OmidBank.Common.Validations;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Applications;

/// <summary>QA PAG-applications: Page &gt;= 1, PageSize 1..200, Term &lt;= 100 like the other lists.</summary>
public sealed class ApplicationListRequestValidator : AbstractValidator<ApplicationListRequest>
{
    public ApplicationListRequestValidator()
    {
        Include(new PagedRequestValidator());
    }
}
