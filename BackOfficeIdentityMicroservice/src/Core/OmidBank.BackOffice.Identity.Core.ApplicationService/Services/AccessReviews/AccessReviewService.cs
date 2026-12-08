using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.AccessReviews;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.DomainService.Policies;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.AccessReviews;
using OmidBank.BackOffice.Identity.Core.Domain.AccessReviews.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.Common.Exceptions;
using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.AccessReviews;

/// <summary>
/// Periodic access review. Opening takes a snapshot of every valid (active user, role) membership. Closing (by an
/// admin or by the job after the deadline) revokes what nobody confirmed and removes the revoked memberships; the
/// users' <c>RolesChanged</c> events then end their sessions.
/// </summary>
public class AccessReviewService(
    IAccessReviewsCommandRepository reviews,
    IPanelUsersCommandRepository users,
    IPanelUsersQueryRepository usersQuery,
    IPermissionsQueryRepository permissionsQuery,
    IRequestContext requestContext,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    AccessAuthority authority,
    ISecurityEventLog securityLog) : IAccessReviewService
{
    private const int DueBatchSize = 20;

    public async Task<Result<AccessReviewResponse>> Open(OpenAccessReviewRequest request, CancellationToken ct)
    {
        if (requestContext.CurrentUserId is not { } actor)
            return ServiceResults.Unauthorized<AccessReviewResponse>();

        var now = Now();
        AccessReview review;
        try
        {
            var memberships = await reviews.RetrieveActiveMembershipsAsync(now, ct);
            review = AccessReview.Open(request.Title, memberships, actor, TimeSpan.FromDays(request.DurationDays), now);
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }

        await reviews.InsertAsync(review, ct);
        return await SaveAsync(review, ct);
    }

    public Task<Result<AccessReviewResponse>> Confirm(AccessReviewDecisionRequest request, CancellationToken ct) =>
        Change(request.Id, (review, actor, now) =>
        {
            review.Confirm(request.PanelUserId, request.RoleId, actor, now);
            return Task.CompletedTask;
        }, ct);

    public Task<Result<AccessReviewResponse>> Revoke(AccessReviewDecisionRequest request, CancellationToken ct) =>
        Change(request.Id, async (review, actor, now) =>
        {
            // QA F-03: revoking needs the same authority as changing the user's roles directly.
            var target = await users.RetrieveAsync(request.PanelUserId, ct);
            if (target is not null && await authority.ActorAsync(now, ct) is { } me)
                AccessAuthorityPolicy.EnsureMayManage(me.Keys, await authority.KeysOfAsync(target, now, ct));

            review.Revoke(request.PanelUserId, request.RoleId, actor, now);
        }, ct);

    public Task<Result<AccessReviewResponse>> Close(Guid id, CancellationToken ct) =>
        Change(id, async (review, _, now) =>
        {
            if (!review.IsOpen)
                throw new AccessReviewClosedException();
            await CloseAndApplyAsync(review, now, ct);
        }, ct);

    public async Task<Result<AccessReviewResponse>> Get(Guid id, CancellationToken ct)
    {
        var review = await reviews.RetrieveAsync(id, ct);
        return review is null ? NotFound() : ServiceResults.Success(AccessReviewResponse.From(review));
    }

    public async Task<Result<PagedResponse<AccessReviewResponse>>> List(AccessReviewListRequest request, CancellationToken ct)
    {
        var page = Math.Max(request.Page, 1);
        var size = Math.Clamp(request.PageSize, 1, PagedRequest.MaxPageSize);
        var (items, total) = await reviews.ListAsync(request.Status, (int)Math.Min((long)(page - 1) * size, int.MaxValue) /* QA PAG-*-5: no int overflow */, size, ct);
        return ServiceResults.Success(new PagedResponse<AccessReviewResponse>
        {
            Items = items.Select(AccessReviewResponse.From).ToList(),
            Total = total,
            Page = page,
            PageSize = size,
        });
    }

    public async Task<int> CloseDueAsync(CancellationToken ct)
    {
        var now = Now();
        var closed = 0;
        foreach (var review in await reviews.RetrieveOpenDueAsync(now, DueBatchSize, ct))
        {
            if (!review.IsOpen)
                continue;

            await CloseAndApplyAsync(review, now, ct);
            await reviews.UpdateAsync(review, ct);
            await unitOfWork.SaveChangesAsync(ct);
            closed++;
        }

        return closed;
    }

    /// <summary>
    /// Closes the review and removes every revoked membership from its user. QA F-03: a removal that would leave no
    /// active user with <see cref="AccessAuthorityPolicy.AccessAdminKeys"/> is skipped (and logged), so a review can
    /// never lock everyone out of the panel.
    /// </summary>
    private async Task CloseAndApplyAsync(AccessReview review, DateTime now, CancellationToken ct)
    {
        review.Close(now);
        var keys = AccessAuthorityPolicy.AccessAdminKeys;
        var admins = (await usersQuery.ActiveHolderIdsAsync(keys, now, ct)).ToHashSet();
        foreach (var byUser in review.RevokedItems.GroupBy(item => item.PanelUserId))
        {
            var user = await users.RetrieveAsync(byUser.Key, ct);
            if (user is null)
                continue;

            var removed = byUser.Select(item => item.RoleId).ToHashSet();
            if (admins.Contains(user.BusinessId) && !await StillHoldsAsync(user, removed, keys, now, ct))
            {
                if (admins.Count == 1)
                {
                    await securityLog.AddAsync(ESecurityEventType.AdminAction, false, user.BusinessId, user.UserName.Value,
                        $"access review {review.BusinessId}: kept, last user with {string.Join(" + ", keys)}", ct);
                    continue;
                }

                admins.Remove(user.BusinessId);
            }

            foreach (var roleId in removed)
                user.Leave(roleId, now);
            await users.UpdateAsync(user, ct);
        }
    }

    private async Task<bool> StillHoldsAsync(PanelUser user, IReadOnlySet<Guid> removedRoleIds,
        IReadOnlyCollection<string> keys, DateTime now, CancellationToken ct)
    {
        var remaining = user.ActiveRoleIdsAt(now).Where(id => !removedRoleIds.Contains(id)).ToList();
        var held = (await permissionsQuery.ActiveKeysAsync(remaining, ct)).Select(key => key.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return keys.All(held.Contains);
    }

    private async Task<Result<AccessReviewResponse>> Change(
        Guid id,
        Func<AccessReview, Guid, DateTime, Task> change,
        CancellationToken ct)
    {
        if (requestContext.CurrentUserId is not { } actor)
            return ServiceResults.Unauthorized<AccessReviewResponse>();

        var review = await reviews.RetrieveAsync(id, ct);
        if (review is null)
            return NotFound();

        try
        {
            await change(review, actor, Now());
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }

        await reviews.UpdateAsync(review, ct);
        return await SaveAsync(review, ct);
    }

    private async Task<Result<AccessReviewResponse>> SaveAsync(AccessReview review, CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResults.Conflict<AccessReviewResponse>();
        }

        return ServiceResults.Success(AccessReviewResponse.From(review));
    }

    private DateTime Now() => timeProvider.GetLocalNow().DateTime;

    private static Result<AccessReviewResponse> NotFound() =>
        ServiceResults.NotFound<AccessReviewResponse>(BackOfficeIdentityErrorCodes.AccessReviewNotFound,
            BackOfficeIdentityErrorMessages.AccessReviewNotFound);

    private static Result<AccessReviewResponse> Failed(BusinessException exception) =>
        ServiceResults.Failed<AccessReviewResponse>(exception, BackOfficeIdentityErrorCodes.AccessReviewRejected);
}
