using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Roles;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Request;
using OmidBank.IdentityAdmin.Endpoints.WebApi.Controllers.Common;
using OmidBank.IdentityAdmin.Endpoints.WebApi.Security;

namespace OmidBank.IdentityAdmin.Endpoints.WebApi.Controllers.Roles;

/// <summary>Roles and groups (Kind), the permissions they grant, and the role → permission matrix.</summary>
[Route("api/v1/roles")]
public class RolesController(ISender sender) : IdentityAdminController
{
    [PanelAuthorize(PanelPermissionKeys.RolesRead)]
    [HttpGet("")]
    public async Task<IActionResult> List([FromQuery] RoleListRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new ListRolesQuery(request), ct));

    [PanelAuthorize(PanelPermissionKeys.RolesRead)]
    [HttpGet("access-matrix")]
    public async Task<IActionResult> AccessMatrix(CancellationToken ct) =>
        Respond(await sender.Send(new GetRoleAccessMatrixQuery(), ct));

    [PanelAuthorize(PanelPermissionKeys.RolesRead)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new GetRoleQuery(id), ct));

    [PanelAuthorize(PanelPermissionKeys.RolesWrite)]
    [HttpPost("")]
    public async Task<IActionResult> Create([FromBody] CreateRoleRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new CreateRoleCommand(request), ct));

    [PanelAuthorize(PanelPermissionKeys.RolesWrite)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateRoleRequest request, CancellationToken ct)
    {
        request.Id = id;
        return Respond(await sender.Send(new UpdateRoleCommand(request), ct));
    }

    [PanelAuthorize(PanelPermissionKeys.RolesWrite)]
    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new SetActiveRoleCommand(id, true), ct));

    [PanelAuthorize(PanelPermissionKeys.RolesWrite)]
    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new SetActiveRoleCommand(id, false), ct));
}
