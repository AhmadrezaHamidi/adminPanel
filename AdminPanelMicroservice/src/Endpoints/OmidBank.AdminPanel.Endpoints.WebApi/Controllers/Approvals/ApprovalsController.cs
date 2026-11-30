using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.Approvals;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Request;
using OmidBank.AdminPanel.Endpoints.WebApi.Controllers.Common;
using OmidBank.AdminPanel.Endpoints.WebApi.Security;

namespace OmidBank.AdminPanel.Endpoints.WebApi.Controllers.Approvals;

/// <summary>
/// Maker-checker: one admin submits a sensitive operation, another approves (it runs then) or rejects it.
/// The requester cannot decide their own request; only the requester can cancel it.
/// </summary>
[Route("api/v1/approvals")]
public class ApprovalsController(ISender sender) : AdminPanelController
{
    [PanelAuthorize(PanelPermissionKeys.ApprovalsRead)]
    [HttpGet("")]
    public async Task<IActionResult> List([FromQuery] ApprovalListRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new ListApprovalsQuery(request), ct));

    [PanelAuthorize(PanelPermissionKeys.ApprovalsRead)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new GetApprovalQuery(id), ct));

    [PanelAuthorize(PanelPermissionKeys.ApprovalsRead)]
    [HttpPost("")]
    public async Task<IActionResult> Submit([FromBody] SubmitApprovalRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new SubmitApprovalCommand(request), ct));

    [PanelAuthorize(PanelPermissionKeys.ApprovalsDecide)]
    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new ApproveApprovalCommand(id), ct));

    [PanelAuthorize(PanelPermissionKeys.ApprovalsDecide)]
    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, [FromBody] ApprovalDecisionRequest request, CancellationToken ct)
    {
        request.Id = id;
        return Respond(await sender.Send(new RejectApprovalCommand(request), ct));
    }

    [PanelAuthorize(PanelPermissionKeys.ApprovalsRead)]
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new CancelApprovalCommand(id), ct));
}
