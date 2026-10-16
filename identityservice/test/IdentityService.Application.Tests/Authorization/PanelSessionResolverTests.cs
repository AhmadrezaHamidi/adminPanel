using IdentityService.Application.Authorization;
using IdentityService.Application.Contracts.Authentication;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.ResolvePanelSession;
using IdentityService.Domain.Authorization;
using OmidBank.Common.JwtHelper;
using static IdentityService.Application.Tests.Build;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Tests.Authorization;

public class PanelSessionResolverTests
{
    private readonly Mock<IJwtService> _jwt = new();
    private readonly Mock<IPermissionProvider> _provider = new();
    private readonly Mock<IPanelSessionStore> _sessions = new();
    private readonly CurrentPanelUser _user = Actor(7, "facility.loans.view");

    public PanelSessionResolverTests()
    {
        _jwt.Setup(j => j.ValidateToken("good")).Returns((true, "", new TokenClaims { UserId = 7 }));
        _jwt.Setup(j => j.ValidateToken("bad")).Returns((false, "", null));
        _provider.Setup(p => p.GetAsync(7, default)).ReturnsAsync(_user);
    }

    private PanelSessionResolver Resolver => new(_jwt.Object, _provider.Object, _sessions.Object);

    [Fact]
    public async Task Valid_token_with_current_session_resolves()
    {
        _sessions.Setup(s => s.Get("good")).Returns(new PanelSession(7, _user.Permissions.PermissionVersion));
        var r = await Resolver.ResolveAsync("good", default);
        Assert.True(r.IsValid);
        Assert.Equal(7, r.User.Id);
    }

    [Fact]
    public async Task Old_permission_version_is_revoked()
    {
        _sessions.Setup(s => s.Get("good")).Returns(new PanelSession(7, _user.Permissions.PermissionVersion - 1));
        Assert.Equal(PanelSessionFailure.SessionRevoked, (await Resolver.ResolveAsync("good", default)).Failure);
    }

    [Fact]
    public async Task Session_of_another_user_is_revoked()
    {
        _sessions.Setup(s => s.Get("good")).Returns(new PanelSession(8, 99));
        Assert.Equal(PanelSessionFailure.SessionRevoked, (await Resolver.ResolveAsync("good", default)).Failure);
    }

    [Fact]
    public async Task Token_is_rejected_after_logout()
    {
        // Store واقعی تا مسیر خروج کامل تست شود: قبلاً Remove نشست را پاک می‌کرد و توکن «ثبت‌نشده» دوباره مجاز می‌شد.
        var store = new RedisPanelSessionStore(new FakeRedis());
        var resolver = new PanelSessionResolver(_jwt.Object, _provider.Object, store);
        store.Save("good", 7, _user.Permissions.PermissionVersion);
        Assert.True((await resolver.ResolveAsync("good", default)).IsValid);

        store.Revoke("good");

        Assert.Equal(PanelSessionFailure.SessionRevoked, (await resolver.ResolveAsync("good", default)).Failure);
    }

    [Fact]
    public async Task Missing_invalid_token_and_inactive_user_fail()
    {
        Assert.Equal(PanelSessionFailure.MissingToken, (await Resolver.ResolveAsync(null, default)).Failure);
        Assert.Equal(PanelSessionFailure.InvalidToken, (await Resolver.ResolveAsync("bad", default)).Failure);
        _provider.Setup(p => p.GetAsync(7, default)).ReturnsAsync((CurrentPanelUser)null);
        Assert.Equal(PanelSessionFailure.UserInactive, (await Resolver.ResolveAsync("good", default)).Failure);
    }

    [Fact]
    public async Task Internal_query_returns_profile_and_grants()
    {
        var m = new Mocks();
        var handler = new ResolvePanelSessionQueryHandler(Resolver, m.Read.Object);

        var ok = await handler.Handle(new ResolvePanelSessionQuery { Token = "good" }, default);
        Assert.True(ok.IsSuccess);
        Assert.Equal(7, ok.Data.PanelUserId);
        Assert.Contains(ok.Data.Grants, g => g.Key == "facility.loans.view" && g.ScopeType == AccessScopeType.Global);

        var revoked = await handler.Handle(new ResolvePanelSessionQuery { Token = "bad" }, default);
        Assert.Equal(EResponseStatusCode.Unauthorized, revoked.StatusCode);
        Assert.Null(revoked.Data);
    }
}
