using IdentityService.Domain.Authorization;

namespace IdentityService.Domain.Tests;

public class AccessScopeTests
{
    [Fact]
    public void Global_covers_everything()
    {
        Assert.True(AccessScope.Global.Covers(ResourceScope.None));
        Assert.True(AccessScope.Global.Covers(new ResourceScope("B1", "C1")));
    }

    [Fact]
    public void Branch_covers_only_same_branch()
    {
        var scope = AccessScope.ForBranch("B1");
        Assert.True(scope.Covers(new ResourceScope("B1", null)));
        Assert.True(scope.Covers(new ResourceScope("B1", "C9")));
        Assert.False(scope.Covers(new ResourceScope("B2", null)));
        Assert.False(scope.Covers(ResourceScope.None));
    }

    [Fact]
    public void Company_covers_only_same_company()
    {
        var scope = AccessScope.ForCompany("C1");
        Assert.True(scope.Covers(new ResourceScope("B9", "C1")));
        Assert.False(scope.Covers(new ResourceScope("B1", "C2")));
        Assert.False(scope.Covers(ResourceScope.None));
    }

    [Theory]
    [InlineData(AccessScopeType.Branch, null)]
    [InlineData(AccessScopeType.Branch, " ")]
    [InlineData(AccessScopeType.Company, "")]
    [InlineData(AccessScopeType.Global, "X")]
    [InlineData((AccessScopeType)9, "X")]
    public void From_rejects_invalid_combinations(AccessScopeType type, string? id)
    {
        var ex = Assert.Throws<IdentityDomainException>(() => AccessScope.From(type, id));
        Assert.Equal(IdentityDomainErrors.InvalidScope, ex.Code);
    }

    [Fact]
    public void From_trims_id_and_equal_scopes_are_equal()
    {
        Assert.Equal(AccessScope.ForBranch("B1"), AccessScope.From(AccessScopeType.Branch, " B1 "));
        Assert.Equal(AccessScope.Global, AccessScope.From(AccessScopeType.Global, null));
        Assert.Equal("Branch:B1", AccessScope.ForBranch("B1").ToString());
    }
}
