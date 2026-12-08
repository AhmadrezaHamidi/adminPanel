using System.Net;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Response;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Paging;

/// <summary>QA PAG-*-5, PAG-*-1/2 and ENV-08: huge numbers answer 200 empty or 400, never 500.</summary>
public class PagingLimitsTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    [Theory]
    [InlineData(Routes.PanelUsers)]
    [InlineData(Routes.Roles)]
    [InlineData(Routes.Branches)]
    [InlineData(Routes.AccessReviews)]
    public async Task The_last_possible_page_is_empty_not_an_error(string route)
    {
        var page = (await Admin.GetAsync<PagedResponse<object>>($"{route}?page={int.MaxValue}&pageSize=200")).ShouldSucceed();

        page.Items.Should().BeEmpty();
    }

    [Theory]
    [InlineData(Routes.Branches)]
    [InlineData(Routes.Applications)]
    [InlineData(Routes.AccessReviews)]
    public async Task Page_zero_and_a_too_large_page_size_are_refused(string route)
    {
        (await Admin.GetAsync<PagedResponse<object>>($"{route}?page=0")).ShouldFail(HttpStatusCode.BadRequest);
        (await Admin.GetAsync<PagedResponse<object>>($"{route}?pageSize=201")).ShouldFail(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_huge_review_duration_is_refused()
    {
        (await Admin.PostAsync<AccessReviewResponse>(Routes.AccessReviews, Build.AccessReview() with { DurationDays = int.MaxValue }))
            .ShouldFail(HttpStatusCode.BadRequest);
    }
}
