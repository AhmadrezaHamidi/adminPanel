using System.Net;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Response;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.BackOffice.Identity.Core.Domain.AccessReviews;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.AccessReviews;

/// <summary>Every access review command and query: open, confirm, revoke, close, get, list.</summary>
public class AccessReviewsTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Open_takes_a_snapshot_of_every_valid_membership()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var request = Build.AccessReview();

        var review = (await Open(request)).ShouldSucceed();

        review.Should().BeEquivalentTo(new { request.Title, Status = EAccessReviewStatus.Open, OpenedBy = (await AdminMe()).UserId });
        review.Deadline.Should().BeCloseTo(review.OpenedAt.AddDays(request.DurationDays), TimeSpan.FromSeconds(1));
        review.Items.Should().ContainSingle(item => item.PanelUserId == user.Id && item.RoleId == user.Roles[0].RoleId)
            .Which.Decision.Should().Be(EAccessReviewDecision.Pending);
    }

    [Fact]
    public async Task Open_refuses_an_empty_title()
    {
        (await Open(Build.AccessReview() with { Title = " " })).ShouldFail(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Confirm_and_revoke_record_the_decision_and_who_made_it()
    {
        var confirmed = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var revoked = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var review = (await Open(Build.AccessReview())).ShouldSucceed();
        var adminId = (await AdminMe()).UserId;

        (await Decide(review.Id, "confirm", confirmed)).ShouldSucceed();
        var after = (await Decide(review.Id, "revoke", revoked)).ShouldSucceed();

        after.Items.Should().ContainSingle(i => i.PanelUserId == confirmed.Id)
            .Which.Should().BeEquivalentTo(new { Decision = EAccessReviewDecision.Confirmed, DecidedBy = adminId });
        after.Items.Should().ContainSingle(i => i.PanelUserId == revoked.Id)
            .Which.Should().BeEquivalentTo(new { Decision = EAccessReviewDecision.Revoked, DecidedBy = adminId });
    }

    [Fact]
    public async Task Nobody_decides_on_their_own_access()
    {
        var review = (await Open(Build.AccessReview())).ShouldSucceed();
        var admin = await AdminMe();
        var own = review.Items.First(item => item.PanelUserId == admin.UserId);

        (await Decide(review.Id, "confirm", own.PanelUserId, own.RoleId))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.AccessReviewRejected);
    }

    [Fact]
    public async Task Decision_needs_an_item_of_the_review_and_an_existing_review()
    {
        var review = (await Open(Build.AccessReview())).ShouldSucceed();

        (await Decide(review.Id, "confirm", Guid.NewGuid(), Guid.NewGuid()))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.AccessReviewRejected);
        (await Decide(Guid.NewGuid(), "revoke", Guid.NewGuid(), Guid.NewGuid()))
            .ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.AccessReviewNotFound);
    }

    [Fact]
    public async Task Close_removes_revoked_and_undecided_memberships_and_keeps_confirmed_ones()
    {
        var (reviewer, reviewerClient) = await Given.SignedInUserAsync(PanelPermissionKeys.AccessReviewsDecide);
        var revoked = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var (undecided, undecidedClient) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);
        var review = (await Open(Build.AccessReview())).ShouldSucceed();

        // Everything else in the shared database stays: the reviewer confirms it, and the admin confirms the reviewer.
        foreach (var item in review.Items.Where(i => i.PanelUserId != revoked.Id && i.PanelUserId != undecided.Id))
            (await Decide(item.PanelUserId == reviewer.Id ? Admin : reviewerClient, review.Id, "confirm", item.PanelUserId, item.RoleId))
                .ShouldSucceed();
        (await Decide(review.Id, "revoke", revoked)).ShouldSucceed();

        var closed = (await Close(review.Id)).ShouldSucceed();

        closed.Status.Should().Be(EAccessReviewStatus.Closed);
        closed.Items.Single(i => i.PanelUserId == revoked.Id).AutoRevoked.Should().BeFalse();
        closed.Items.Single(i => i.PanelUserId == undecided.Id)
            .Should().BeEquivalentTo(new { Decision = EAccessReviewDecision.Revoked, AutoRevoked = true });
        (await RolesOf(revoked.Id)).Should().BeEmpty();
        (await RolesOf(undecided.Id)).Should().BeEmpty();
        (await undecidedClient.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
        (await reviewerClient.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();

        (await Close(review.Id)).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.AccessReviewRejected);
        (await Decide(review.Id, "confirm", revoked)).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.AccessReviewRejected);
    }

    [Fact]
    public async Task Close_of_an_unknown_review_is_not_found()
    {
        (await Close(Guid.NewGuid())).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.AccessReviewNotFound);
    }

    [Fact]
    public async Task Get_and_list_find_the_review_by_status()
    {
        var review = (await Open(Build.AccessReview())).ShouldSucceed();

        (await Admin.GetAsync<AccessReviewResponse>($"{Routes.AccessReviews}/{review.Id}")).ShouldSucceed()
            .Should().BeEquivalentTo(review);
        (await List("status=Open")).Should().Contain(r => r.Id == review.Id);
        (await List("status=Closed")).Should().NotContain(r => r.Id == review.Id);
        (await Admin.GetAsync<AccessReviewResponse>($"{Routes.AccessReviews}/{Guid.NewGuid()}"))
            .ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.AccessReviewNotFound);
    }

    private Task<ApiResponse<AccessReviewResponse>> Open(OpenAccessReviewRequest request) =>
        Admin.PostAsync<AccessReviewResponse>(Routes.AccessReviews, request);

    private Task<ApiResponse<AccessReviewResponse>> Close(Guid id) =>
        Admin.PostAsync<AccessReviewResponse>($"{Routes.AccessReviews}/{id}/close");

    private Task<ApiResponse<AccessReviewResponse>> Decide(Guid reviewId, string decision, PanelUserResponse user) =>
        Decide(reviewId, decision, user.Id, user.Roles[0].RoleId);

    private Task<ApiResponse<AccessReviewResponse>> Decide(Guid reviewId, string decision, Guid userId, Guid roleId) =>
        Decide(Admin, reviewId, decision, userId, roleId);

    private static Task<ApiResponse<AccessReviewResponse>> Decide(ApiClient reviewer, Guid reviewId, string decision, Guid userId, Guid roleId) =>
        reviewer.PostAsync<AccessReviewResponse>($"{Routes.AccessReviews}/{reviewId}/{decision}",
            new AccessReviewDecisionRequest { PanelUserId = userId, RoleId = roleId });

    private async Task<IReadOnlyList<AccessReviewResponse>> List(string query) =>
        (await Admin.GetAsync<PagedResponse<AccessReviewResponse>>($"{Routes.AccessReviews}?{query}&pageSize=200")).ShouldSucceed().Items;

    private async Task<PanelAccessResponse> AdminMe() => (await Admin.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();

    private async Task<IReadOnlyList<Guid>> RolesOf(Guid userId) =>
        (await Admin.GetAsync<PanelUserResponse>($"{Routes.PanelUsers}/{userId}")).ShouldSucceed().Roles.Select(r => r.RoleId).ToList();
}
