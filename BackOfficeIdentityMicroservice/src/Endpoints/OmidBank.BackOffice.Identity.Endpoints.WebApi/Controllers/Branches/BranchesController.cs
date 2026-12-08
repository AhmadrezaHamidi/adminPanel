using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Branches;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Request;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Controllers.Common;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Controllers.Branches;

/// <summary>فهرست مرجع شعب (کد بعد از ثبت ثابت است؛ نام قابل تغییر). کد شعبهٔ کاربر پنل باید از همین فهرست باشد.</summary>
[Route("api/v1/branches")]
public class BranchesController(ISender sender) : BackOfficeIdentityController
{
    [PanelAuthorize(PanelPermissionKeys.BranchesRead)]
    [HttpGet("")]
    public async Task<IActionResult> List([FromQuery] BranchListRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new ListBranchesQuery(request), ct));

    [PanelAuthorize(PanelPermissionKeys.BranchesRead)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new GetBranchQuery(id), ct));

    [PanelAuthorize(PanelPermissionKeys.BranchesWrite)]
    [HttpPost("")]
    public async Task<IActionResult> Create([FromBody] CreateBranchRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new CreateBranchCommand(request), ct));

    [PanelAuthorize(PanelPermissionKeys.BranchesWrite)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBranchRequest request, CancellationToken ct)
    {
        request.Id = id;
        return Respond(await sender.Send(new UpdateBranchCommand(request), ct));
    }

    [PanelAuthorize(PanelPermissionKeys.BranchesWrite)]
    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new SetActiveBranchCommand(id, true), ct));

    [PanelAuthorize(PanelPermissionKeys.BranchesWrite)]
    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new SetActiveBranchCommand(id, false), ct));
}
