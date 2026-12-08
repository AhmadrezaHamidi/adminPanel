using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.AccessReviews;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Request;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Controllers.Common;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Controllers.AccessReviews;

/// <summary>
/// Periodic access review: open (snapshot of every valid membership), confirm or revoke each (user, role), close.
/// Closing, or the deadline passing, revokes what nobody confirmed and removes those memberships.
/// </summary>
[Route("api/v1/access-reviews")]
public class AccessReviewsController(ISender sender) : BackOfficeIdentityController
{
    [PanelAuthorize(PanelPermissionKeys.AccessReviewsRead)]
    [HttpGet("")]
    public async Task<IActionResult> List([FromQuery] AccessReviewListRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new ListAccessReviewsQuery(request), ct));

    [PanelAuthorize(PanelPermissionKeys.AccessReviewsRead)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new GetAccessReviewQuery(id), ct));

    [PanelAuthorize(PanelPermissionKeys.AccessReviewsDecide)]
    [HttpPost("")]
    public async Task<IActionResult> Open([FromBody] OpenAccessReviewRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new OpenAccessReviewCommand(request), ct));

    [PanelAuthorize(PanelPermissionKeys.AccessReviewsDecide)]
    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, [FromBody] AccessReviewDecisionRequest request, CancellationToken ct)
    {
        request.Id = id;
        return Respond(await sender.Send(new ConfirmAccessReviewItemCommand(request), ct));
    }

    [PanelAuthorize(PanelPermissionKeys.AccessReviewsDecide)]
    [HttpPost("{id:guid}/revoke")]
    public async Task<IActionResult> Revoke(Guid id, [FromBody] AccessReviewDecisionRequest request, CancellationToken ct)
    {
        request.Id = id;
        return Respond(await sender.Send(new RevokeAccessReviewItemCommand(request), ct));
    }

    [PanelAuthorize(PanelPermissionKeys.AccessReviewsDecide)]
    [HttpPost("{id:guid}/close")]
    public async Task<IActionResult> Close(Guid id, CancellationToken ct) =>
        Respond(await sender.Send(new CloseAccessReviewCommand(id), ct));
}
