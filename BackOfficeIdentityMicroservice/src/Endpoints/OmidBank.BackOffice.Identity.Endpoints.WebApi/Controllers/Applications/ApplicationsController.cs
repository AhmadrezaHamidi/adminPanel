using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Applications;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Applications.Request;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Controllers.Common;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Controllers.Applications;

/// <summary>Applications a panel user belongs to (ApplicationName is fixed after creation; the title can change).</summary>
[Route("api/v1/applications")]
public class ApplicationsController(ISender sender) : BackOfficeIdentityController
{
    [PanelAuthorize(PanelPermissionKeys.ApplicationsRead)]
    [HttpGet("")]
    public async Task<IActionResult> List([FromQuery] ApplicationListRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new ListApplicationsQuery(request), ct));

    [PanelAuthorize(PanelPermissionKeys.ApplicationsRead)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new GetApplicationQuery(id), ct));

    [PanelAuthorize(PanelPermissionKeys.ApplicationsWrite)]
    [HttpPost("")]
    public async Task<IActionResult> Create([FromBody] CreateApplicationRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new CreateApplicationCommand(request), ct));

    [PanelAuthorize(PanelPermissionKeys.ApplicationsWrite)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateApplicationRequest request, CancellationToken ct)
    {
        request.Id = id;
        return Respond(await sender.Send(new UpdateApplicationCommand(request), ct));
    }

    [PanelAuthorize(PanelPermissionKeys.ApplicationsWrite)]
    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new SetActiveApplicationCommand(id, true), ct));

    [PanelAuthorize(PanelPermissionKeys.ApplicationsWrite)]
    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new SetActiveApplicationCommand(id, false), ct));
}
