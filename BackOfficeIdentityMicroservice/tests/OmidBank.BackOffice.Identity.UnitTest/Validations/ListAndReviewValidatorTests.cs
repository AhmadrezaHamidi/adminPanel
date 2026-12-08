using OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.AccessReviews;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Applications;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Branches;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Applications.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Request;

namespace OmidBank.BackOffice.Identity.UnitTest.Validations;

/// <summary>QA PAG-branches/applications/access-reviews and ENV-08: the same paging rules as the other lists.</summary>
public class ListAndReviewValidatorTests
{
    [Theory]
    [InlineData(0, 20, false)]
    [InlineData(1, 201, false)]
    [InlineData(1, 20, true)]
    [InlineData(int.MaxValue, 200, true)]
    public void list_paging_is_checked_like_the_other_lists(int page, int size, bool valid)
    {
        new BranchListRequestValidator().Validate(new BranchListRequest { Page = page, PageSize = size }).IsValid.Should().Be(valid);
        new ApplicationListRequestValidator().Validate(new ApplicationListRequest { Page = page, PageSize = size }).IsValid.Should().Be(valid);
        new AccessReviewListRequestValidator().Validate(new AccessReviewListRequest { Page = page, PageSize = size }).IsValid.Should().Be(valid);
    }

    [Fact]
    public void a_search_term_over_100_characters_is_refused()
    {
        new BranchListRequestValidator().Validate(new BranchListRequest { Term = new string('x', 101) }).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(365, true)]
    [InlineData(366, false)]
    [InlineData(int.MaxValue, false)]
    public void a_review_lasts_1_to_365_days(int days, bool valid)
    {
        new OpenAccessReviewRequestValidator().Validate(new OpenAccessReviewRequest { Title = "t", DurationDays = days })
            .IsValid.Should().Be(valid);
    }
}
