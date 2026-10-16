using System.Text.Json;
using IdentityService.Application.Authorization;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.IRepositories;
using static IdentityService.Application.Tests.Build;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Tests.Authorization;

public class PermissionProviderTests
{
    private readonly Mock<IPanelUserRepository> _users = new();
    private readonly FakeRedis _redis = new();

    [Fact]
    public async Task Inactive_or_missing_user_gets_null()
    {
        _users.Setup(u => u.GetAccessStateAsync(1, default)).ReturnsAsync(new PanelUserAccessState(1, "u", false, 1));
        var provider = new PermissionProvider(_users.Object, _redis);

        Assert.Null(await provider.GetAsync(1, default));
        Assert.Null(await provider.GetAsync(2, default));
    }

    [Fact]
    public async Task Cache_miss_builds_from_db_and_caches_under_versioned_key()
    {
        var user = User(1, (Role(AccessScopeType.Global, "k"), AccessScope.Global));
        _users.Setup(u => u.GetAccessStateAsync(1, default)).ReturnsAsync(new PanelUserAccessState(1, user.UserName, true, user.PermissionVersion));
        _users.Setup(u => u.GetWithPermissionsAsync(1, default)).ReturnsAsync(user);

        var current = await new PermissionProvider(_users.Object, _redis).GetAsync(1, default);

        Assert.True(current.Permissions.Can("k", ResourceScope.None));
        Assert.Contains($"panel:perm:1:v{user.PermissionVersion}", _redis.Store.Keys);
    }

    [Fact]
    public async Task Cache_hit_skips_db_and_old_version_cache_is_ignored()
    {
        var user = User(1, (Role(AccessScopeType.Global, "k"), AccessScope.Global));
        var snapshot = EffectivePermissions.Build(user).ToSnapshot();
        _redis.Write($"panel:perm:1:v{snapshot.PermissionVersion}", JsonSerializer.Serialize(snapshot), ECacheTime.OneDay);
        _users.Setup(u => u.GetAccessStateAsync(1, default)).ReturnsAsync(new PanelUserAccessState(1, "u", true, snapshot.PermissionVersion));
        var provider = new PermissionProvider(_users.Object, _redis);

        Assert.True((await provider.GetAsync(1, default)).Permissions.Can("k", ResourceScope.None));
        _users.Verify(u => u.GetWithPermissionsAsync(It.IsAny<int>(), default), Times.Never);

        // نسخه بالا رفت → کش قدیمی استفاده نمی‌شود
        user.InvalidateSessions(null, Now);
        _users.Setup(u => u.GetAccessStateAsync(1, default)).ReturnsAsync(new PanelUserAccessState(1, "u", true, user.PermissionVersion));
        _users.Setup(u => u.GetWithPermissionsAsync(1, default)).ReturnsAsync(user);
        await provider.GetAsync(1, default);
        _users.Verify(u => u.GetWithPermissionsAsync(1, default), Times.Once);
    }
}

public class SessionStoreAndLimiterTests
{
    [Fact]
    public void Session_store_round_trips_and_never_stores_raw_token_as_key()
    {
        var redis = new FakeRedis();
        var store = new RedisPanelSessionStore(redis);

        store.Save("secret.jwt.value", 7, 3);

        Assert.Equal(new PanelSession(7, 3), store.Get("secret.jwt.value"));
        Assert.DoesNotContain(redis.Store.Keys, k => k.Contains("secret.jwt.value"));
        Assert.Null(store.Get("other"));
        store.Revoke("secret.jwt.value");
        Assert.True(store.Get("secret.jwt.value")!.Revoked);   // باطل، نه حذف (حذف = ثبت‌نشده = مجاز)
    }

    [Fact]
    public void Limiter_locks_after_max_failures_case_insensitively_and_resets()
    {
        var limiter = new RedisLoginAttemptLimiter(new FakeRedis());

        for (var i = 0; i < RedisLoginAttemptLimiter.MaxFailures - 1; i++) limiter.RegisterFailure("Admin");
        Assert.False(limiter.IsLocked("admin"));
        limiter.RegisterFailure("ADMIN");
        Assert.True(limiter.IsLocked("admin"));
        limiter.Reset("admin");
        Assert.False(limiter.IsLocked("Admin"));
    }
}
