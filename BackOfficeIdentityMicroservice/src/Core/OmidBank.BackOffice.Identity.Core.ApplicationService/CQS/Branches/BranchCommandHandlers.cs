using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Branches;

/// <summary>Every MediatR message of the Branch module; each goes straight to <see cref="IBranchCatalogService"/>.</summary>
public sealed class BranchCommandHandlers(IBranchCatalogService service) :
    IRequestHandler<CreateBranchCommand, Result<BranchResponse>>,
    IRequestHandler<UpdateBranchCommand, Result<BranchResponse>>,
    IRequestHandler<SetActiveBranchCommand, Result<BranchResponse>>,
    IRequestHandler<GetBranchQuery, Result<BranchResponse>>,
    IRequestHandler<ListBranchesQuery, Result<PagedResponse<BranchResponse>>>
{
    public Task<Result<BranchResponse>> Handle(CreateBranchCommand command, CancellationToken ct) => service.Create(command.Request, ct);

    public Task<Result<BranchResponse>> Handle(UpdateBranchCommand command, CancellationToken ct) => service.Update(command.Request, ct);

    public Task<Result<BranchResponse>> Handle(SetActiveBranchCommand command, CancellationToken ct) => service.SetActive(command.Id, command.IsActive, ct);

    public Task<Result<BranchResponse>> Handle(GetBranchQuery query, CancellationToken ct) => service.Get(query.Id, ct);

    public Task<Result<PagedResponse<BranchResponse>>> Handle(ListBranchesQuery query, CancellationToken ct) => service.List(query.Request, ct);
}
