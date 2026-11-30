using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Permissions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Request;
using OmidBank.IdentityAdmin.Endpoints.WebApi.Controllers.Common;
using OmidBank.IdentityAdmin.Endpoints.WebApi.Security;

namespace OmidBank.IdentityAdmin.Endpoints.WebApi.Controllers.Permissions;

/// <summary>Permissions: menu items and API keys (admin.users.read, ...).</summary>
[Route("api/v1/permissions")]
public class PermissionsController(ISender sender) : IdentityAdminController
{
    [PanelAuthorize(PanelPermissionKeys.PermissionsRead)]
    [HttpGet("")]
    public async Task<IActionResult> List([FromQuery] PermissionListRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new ListPermissionsQuery(request), ct));

    [PanelAuthorize(PanelPermissionKeys.PermissionsRead)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new GetPermissionQuery(id), ct));

    [PanelAuthorize(PanelPermissionKeys.PermissionsWrite)]
    [HttpPost("")]
    public async Task<IActionResult> Create([FromBody] CreatePermissionRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new CreatePermissionCommand(request), ct));

    [PanelAuthorize(PanelPermissionKeys.PermissionsWrite)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePermissionRequest request, CancellationToken ct)
    {
        request.Id = id;
        return Respond(await sender.Send(new UpdatePermissionCommand(request), ct));
    }

    [PanelAuthorize(PanelPermissionKeys.PermissionsWrite)]
    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new SetActivePermissionCommand(id, true), ct));

    [PanelAuthorize(PanelPermissionKeys.PermissionsWrite)]
    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new SetActivePermissionCommand(id, false), ct));
}
