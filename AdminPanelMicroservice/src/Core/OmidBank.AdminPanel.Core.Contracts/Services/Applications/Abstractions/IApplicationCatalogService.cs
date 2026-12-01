using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Applications.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Applications.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Applications.Abstractions;

public interface IApplicationCatalogService
{
    Task<Result<ApplicationResponse>> Create(CreateApplicationRequest request, CancellationToken ct);

    Task<Result<ApplicationResponse>> Update(UpdateApplicationRequest request, CancellationToken ct);

    Task<Result<ApplicationResponse>> SetActive(Guid id, bool isActive, CancellationToken ct);

    Task<Result<ApplicationResponse>> Get(Guid id, CancellationToken ct);

    Task<Result<PagedResponse<ApplicationResponse>>> List(ApplicationListRequest request, CancellationToken ct);
}
