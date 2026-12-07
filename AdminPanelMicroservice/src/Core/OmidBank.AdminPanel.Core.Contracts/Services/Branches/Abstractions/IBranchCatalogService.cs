using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Branches.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Branches.Response;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Branches.Abstractions;

public interface IBranchCatalogService
{
    Task<Result<BranchResponse>> Create(CreateBranchRequest request, CancellationToken ct);

    Task<Result<BranchResponse>> Update(UpdateBranchRequest request, CancellationToken ct);

    Task<Result<BranchResponse>> SetActive(Guid id, bool isActive, CancellationToken ct);

    Task<Result<BranchResponse>> Get(Guid id, CancellationToken ct);

    Task<Result<PagedResponse<BranchResponse>>> List(BranchListRequest request, CancellationToken ct);
}
