using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Applications.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Applications.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Applications.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Applications;

public sealed record CreateApplicationCommand(CreateApplicationRequest Request) : IRequest<Result<ApplicationResponse>>;

public sealed record UpdateApplicationCommand(UpdateApplicationRequest Request) : IRequest<Result<ApplicationResponse>>;

public sealed record SetActiveApplicationCommand(Guid Id, bool IsActive) : IRequest<Result<ApplicationResponse>>;

public sealed record GetApplicationQuery(Guid Id) : IRequest<Result<ApplicationResponse>>;

public sealed record ListApplicationsQuery(ApplicationListRequest Request) : IRequest<Result<PagedResponse<ApplicationResponse>>>;

/// <summary>Every MediatR message of the Application module; each goes straight to <see cref="IApplicationCatalogService"/>.</summary>
public sealed class ApplicationCommandHandlers(IApplicationCatalogService service) :
    IRequestHandler<CreateApplicationCommand, Result<ApplicationResponse>>,
    IRequestHandler<UpdateApplicationCommand, Result<ApplicationResponse>>,
    IRequestHandler<SetActiveApplicationCommand, Result<ApplicationResponse>>,
    IRequestHandler<GetApplicationQuery, Result<ApplicationResponse>>,
    IRequestHandler<ListApplicationsQuery, Result<PagedResponse<ApplicationResponse>>>
{
    public Task<Result<ApplicationResponse>> Handle(CreateApplicationCommand command, CancellationToken ct) => service.Create(command.Request, ct);

    public Task<Result<ApplicationResponse>> Handle(UpdateApplicationCommand command, CancellationToken ct) => service.Update(command.Request, ct);

    public Task<Result<ApplicationResponse>> Handle(SetActiveApplicationCommand command, CancellationToken ct) => service.SetActive(command.Id, command.IsActive, ct);

    public Task<Result<ApplicationResponse>> Handle(GetApplicationQuery query, CancellationToken ct) => service.Get(query.Id, ct);

    public Task<Result<PagedResponse<ApplicationResponse>>> Handle(ListApplicationsQuery query, CancellationToken ct) => service.List(query.Request, ct);
}
