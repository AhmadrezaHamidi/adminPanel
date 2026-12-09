using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Controllers.Common;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Controllers.PanelUsers;

/// <summary>Panel users: create (Shahkar check), edit, roles and groups, activate/deactivate, password reset, forced logout.</summary>
[Route("api/v1/panel-users")]
public class PanelUsersController(ISender sender) : BackOfficeIdentityController
{
    [PanelAuthorize(PanelPermissionKeys.UsersRead)]
    [HttpGet("")]
    public async Task<IActionResult> List([FromQuery] PanelUserListRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new ListPanelUsersQuery(request), ct));

    [PanelAuthorize(PanelPermissionKeys.UsersRead)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new GetPanelUserQuery(id), ct));

    [PanelAuthorize(PanelPermissionKeys.UsersWrite)]
    [HttpPost("")]
    public async Task<IActionResult> Create([FromBody] CreatePanelUserRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new CreatePanelUserCommand(request), ct));

    [PanelAuthorize(PanelPermissionKeys.UsersWrite)]
    [RequireStepUp]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePanelUserRequest request, CancellationToken ct)
    {
        request.Id = id;
        return Respond(await sender.Send(new UpdatePanelUserCommand(request), ct));
    }

    [PanelAuthorize(PanelPermissionKeys.UsersWrite)]
    [RequireStepUp]
    [HttpPut("{id:guid}/roles")]
    public async Task<IActionResult> ChangeRoles(Guid id, [FromBody] ChangePanelUserRolesRequest request, CancellationToken ct)
    {
        request.Id = id;
        return Respond(await sender.Send(new ChangePanelUserRolesCommand(request), ct));
    }

    [PanelAuthorize(PanelPermissionKeys.UsersWrite)]
    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new SetActivePanelUserCommand(id, true), ct));

    [PanelAuthorize(PanelPermissionKeys.UsersWrite)]
    [RequireStepUp]
    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new SetActivePanelUserCommand(id, false), ct));

    [PanelAuthorize(PanelPermissionKeys.UsersWrite)]
    [RequireStepUp]
    [HttpPost("{id:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(Guid id, [FromBody] ResetPanelUserPasswordRequest request, CancellationToken ct)
    {
        request.Id = id;
        return Respond(await sender.Send(new ResetPanelUserPasswordCommand(request), ct));
    }

    /// <summary>«خروج اجباری»: ends every session of the user.</summary>
    [PanelAuthorize(PanelPermissionKeys.UsersWrite)]
    [HttpPost("{id:guid}/revoke-sessions")]
    public async Task<IActionResult> RevokeSessions(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new RevokePanelUserSessionsCommand(id), ct));
}
