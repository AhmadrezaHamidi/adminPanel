using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Branches;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Response;
using OmidBank.BackOffice.Identity.Core.Domain.Branches;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.Common.Exceptions;
using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Branches;

/// <summary>فهرست مرجع شعب: ثبت، تغییر نام، فعال/غیرفعال، فهرست (همان الگوی ApplicationCatalogService).</summary>
public class BranchCatalogService(
    IBranchesCommandRepository branches,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IBranchCatalogService
{
    public async Task<Result<BranchResponse>> Create(CreateBranchRequest request, CancellationToken ct)
    {
        Branch branch;
        try
        {
            branch = Branch.Register(request.Code, request.Title, Now());
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }

        if (await branches.CodeExistsAsync(branch.Code.Value, ct))
            return Duplicated();

        await branches.InsertAsync(branch, ct);
        return await SaveAsync(branch, ct);
    }

    public Task<Result<BranchResponse>> Update(UpdateBranchRequest request, CancellationToken ct) =>
        Change(request.Id, (branch, now) => branch.ChangeTitle(request.Title, now), ct);

    public Task<Result<BranchResponse>> SetActive(Guid id, bool isActive, CancellationToken ct) =>
        Change(id, (branch, now) =>
        {
            if (isActive)
                branch.Activate(now);
            else
                branch.Deactivate(now);
        }, ct);

    public async Task<Result<BranchResponse>> Get(Guid id, CancellationToken ct)
    {
        var branch = await branches.RetrieveAsync(id, ct);
        return branch is null ? NotFound() : ServiceResults.Success(BranchResponse.From(branch));
    }

    public async Task<Result<PagedResponse<BranchResponse>>> List(BranchListRequest request, CancellationToken ct)
    {
        var page = Math.Max(request.Page, 1);
        var size = Math.Clamp(request.PageSize, 1, PagedRequest.MaxPageSize);
        var (items, total) = await branches.ListAsync(request.Term, request.IsActive, (int)Math.Min((long)(page - 1) * size, int.MaxValue) /* QA PAG-*-5: no int overflow */, size, ct);
        return ServiceResults.Success(new PagedResponse<BranchResponse>
        {
            Items = items.Select(BranchResponse.From).ToList(),
            Total = total,
            Page = page,
            PageSize = size,
        });
    }

    private async Task<Result<BranchResponse>> Change(Guid id, Action<Branch, DateTime> change, CancellationToken ct)
    {
        var branch = await branches.RetrieveAsync(id, ct);
        if (branch is null)
            return NotFound();

        try
        {
            change(branch, Now());
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }

        await branches.UpdateAsync(branch, ct);
        return await SaveAsync(branch, ct);
    }

    private async Task<Result<BranchResponse>> SaveAsync(Branch branch, CancellationToken ct)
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
            return ServiceResults.Conflict<BranchResponse>();
        }

        return ServiceResults.Success(BranchResponse.From(branch));
    }

    private DateTime Now() => timeProvider.GetLocalNow().DateTime;

    private static Result<BranchResponse> NotFound() =>
        ServiceResults.NotFound<BranchResponse>(BackOfficeIdentityErrorCodes.BranchNotFound, BackOfficeIdentityErrorMessages.BranchNotFound);

    private static Result<BranchResponse> Duplicated() =>
        ServiceResults.Duplicated<BranchResponse>(BackOfficeIdentityErrorCodes.BranchDuplicated,
            BackOfficeIdentityErrorMessages.BranchCodeDuplicated);

    private static Result<BranchResponse> Failed(BusinessException exception) =>
        ServiceResults.Failed<BranchResponse>(exception, BackOfficeIdentityErrorCodes.BranchRejected);
}
