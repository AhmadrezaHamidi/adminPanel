using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Applications;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Applications.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Applications.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Applications.Response;
using OmidBank.BackOffice.Identity.Core.Domain.Applications;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.Common.Exceptions;
using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Applications;

/// <summary>Applications (systems) a panel user can be defined for: create, rename the title, activate, list.</summary>
public class ApplicationCatalogService(
    IApplicationsCommandRepository applications,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IApplicationCatalogService
{
    public async Task<Result<ApplicationResponse>> Create(CreateApplicationRequest request, CancellationToken ct)
    {
        Application application;
        try
        {
            application = Application.Register(request.ApplicationName, request.Title, Now());
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }

        if (await applications.NameExistsAsync(application.Name, ct))
            return Duplicated();

        await applications.InsertAsync(application, ct);
        return await SaveAsync(application, ct);
    }

    public Task<Result<ApplicationResponse>> Update(UpdateApplicationRequest request, CancellationToken ct) =>
        Change(request.Id, (application, now) => application.ChangeTitle(request.Title, now), ct);

    public Task<Result<ApplicationResponse>> SetActive(Guid id, bool isActive, CancellationToken ct) =>
        Change(id, (application, now) =>
        {
            if (isActive)
                application.Activate(now);
            else
                application.Deactivate(now);
        }, ct);

    public async Task<Result<ApplicationResponse>> Get(Guid id, CancellationToken ct)
    {
        var application = await applications.RetrieveAsync(id, ct);
        return application is null ? NotFound() : ServiceResults.Success(ApplicationResponse.From(application));
    }

    public async Task<Result<PagedResponse<ApplicationResponse>>> List(ApplicationListRequest request, CancellationToken ct)
    {
        var page = Math.Max(request.Page, 1);
        var size = Math.Clamp(request.PageSize, 1, PagedRequest.MaxPageSize);
        var (items, total) = await applications.ListAsync(request.Term, request.IsActive, (int)Math.Min((long)(page - 1) * size, int.MaxValue) /* QA PAG-*-5: no int overflow */, size, ct);
        return ServiceResults.Success(new PagedResponse<ApplicationResponse>
        {
            Items = items.Select(ApplicationResponse.From).ToList(),
            Total = total,
            Page = page,
            PageSize = size,
        });
    }

    private async Task<Result<ApplicationResponse>> Change(Guid id, Action<Application, DateTime> change, CancellationToken ct)
    {
        var application = await applications.RetrieveAsync(id, ct);
        if (application is null)
            return NotFound();

        try
        {
            change(application, Now());
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }

        await applications.UpdateAsync(application, ct);
        return await SaveAsync(application, ct);
    }

    private async Task<Result<ApplicationResponse>> SaveAsync(Application application, CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DuplicateRecordException)
        {
            return Duplicated();
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResults.Conflict<ApplicationResponse>();
        }

        return ServiceResults.Success(ApplicationResponse.From(application));
    }

    private DateTime Now() => timeProvider.GetLocalNow().DateTime;

    private static Result<ApplicationResponse> NotFound() =>
        ServiceResults.NotFound<ApplicationResponse>(BackOfficeIdentityErrorCodes.ApplicationNotFound,
            BackOfficeIdentityErrorMessages.ApplicationNotFound);

    private static Result<ApplicationResponse> Duplicated() =>
        ServiceResults.Duplicated<ApplicationResponse>(BackOfficeIdentityErrorCodes.ApplicationDuplicated,
            BackOfficeIdentityErrorMessages.ApplicationNameDuplicated);

    private static Result<ApplicationResponse> Failed(BusinessException exception) =>
        ServiceResults.Failed<ApplicationResponse>(exception, BackOfficeIdentityErrorCodes.ApplicationRejected);
}
