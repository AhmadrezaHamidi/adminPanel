using System.Reflection;
using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.Authentication;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.IRepositories;
using Microsoft.Extensions.Caching.Memory;
using OmidBank.Common.Cache;
using static IdentityService.AdminPanel.Tests.TestData;

namespace IdentityService.AdminPanel.Tests;

/// <summary>
/// قواعد لایهٔ Application: انتساب نقش (یک دامنه برای هر کاربر)، نشست Redis (خروج اجباری)،
/// کش مجوز و ساخت منو از ردیف‌های PanelMenu.
/// </summary>
public class ApplicationRuleTests
{
    // ── انتساب نقش ──────────────────────────────────────────────

    private static readonly PanelMenuEntity CompaniesView = Menu("facility.companies.view", isInternal: false);
    private static readonly PanelMenuEntity PersonnelView = Menu("facility.personnel.view", isInternal: false);
    private static readonly RoleEntity Admin = Role("admin", AccessScopeType.Global, CompaniesView, PersonnelView);
    private static readonly RoleEntity BranchUser = Role("branch_user", AccessScopeType.Branch, CompaniesView);
    private static readonly RoleEntity CompanyHr = Role("company_hr", AccessScopeType.Company, PersonnelView);
    private static readonly RoleEntity CompanyManager = Role("company_manager", AccessScopeType.Company, PersonnelView);

    private static AssignmentResolver Resolver() => new(new FakeRoles(Admin, BranchUser, CompanyHr, CompanyManager));
    private static RoleAssignmentInput Input(RoleEntity role, AccessScopeType type, string? id = null) =>
        new() { RoleId = role.Id, Scope = new ScopeInput { ScopeType = type, ScopeId = id } };
    private static readonly EffectivePermissions GlobalAdmin = EffectivePermissions.Build(UserWith(Admin));

    [Fact]
    public async Task A1_branch_role_gets_the_users_branch_and_rejects_another_branch()
    {
        var ok = await Resolver().ResolveAsync([Input(BranchUser, AccessScopeType.Branch, "150002")], "150002", GlobalAdmin, [], null, default);
        Assert.Null(ok.Error);
        Assert.Equal(AccessScope.ForBranch("150002"), ok.Scope);

        var other = await Resolver().ResolveAsync([Input(BranchUser, AccessScopeType.Branch, "150003")], "150002", GlobalAdmin, [], null, default);
        Assert.Contains("150002", other.Error);
    }

    [Fact]
    public async Task A2_one_company_per_user_and_one_scope_type()
    {
        var two = await Resolver().ResolveAsync(
            [Input(CompanyHr, AccessScopeType.Company, "1"), Input(CompanyManager, AccessScopeType.Company, "2")], "150002", GlobalAdmin, [], null, default);
        Assert.Contains("فقط یک شرکت", two.Error);

        var mixed = await Resolver().ResolveAsync(
            [Input(Admin, AccessScopeType.Global), Input(BranchUser, AccessScopeType.Branch, "150002")], "150002", GlobalAdmin, [], null, default);
        Assert.Contains("یک نوع دامنه", mixed.Error);

        var same = await Resolver().ResolveAsync(
            [Input(CompanyHr, AccessScopeType.Company, "1"), Input(CompanyManager, AccessScopeType.Company, "1")], "150002", GlobalAdmin, [], null, default);
        Assert.Null(same.Error);
        Assert.Equal("1", same.CompanyId);
    }

    [Fact]
    public async Task A3_scope_must_match_the_roles_allowed_scope_type()
    {
        var wrong = await Resolver().ResolveAsync([Input(CompanyHr, AccessScopeType.Global)], "150002", GlobalAdmin, [], null, default);
        Assert.Contains("فقط با دامنهٔ شرکت", wrong.Error);
    }

    [Fact]
    public async Task A4_actor_cannot_give_a_role_with_keys_they_do_not_have()
    {
        var branchActor = EffectivePermissions.Build(UserWith(BranchUser, branchCode: "150002"));
        var denied = await Resolver().ResolveAsync([Input(CompanyHr, AccessScopeType.Company, "1")], "150002", branchActor, [], null, default);
        Assert.Contains(PersonnelView.PermissionKey!, denied.Error);
    }

    // ── نشست ────────────────────────────────────────────────────

    [Fact]
    public void N1_revoke_all_closes_old_sessions_and_new_logins_work()
    {
        var sessions = new RedisPanelSessionStore(FakeRedis.Create());
        sessions.Save("t1", 7);
        sessions.Save("t2", 7);
        sessions.Save("other", 8);
        Assert.Equal(7, sessions.Get("t1")!.PanelUserId);

        sessions.RevokeAll(7);
        Assert.Null(sessions.Get("t1"));
        Assert.Null(sessions.Get("t2"));
        Assert.NotNull(sessions.Get("other"));   // کاربر دیگر دست نخورد

        sessions.Save("t3", 7);
        Assert.NotNull(sessions.Get("t3"));

        sessions.Revoke("t3");
        Assert.Null(sessions.Get("t3"));
        Assert.Null(sessions.Get("never-saved"));   // بسته، نه باز
    }

    // ── کش مجوز ─────────────────────────────────────────────────

    [Fact]
    public async Task C1_permissions_are_cached_and_invalidate_reloads_them()
    {
        var user = UserWith(Admin);
        var repository = FakeUsers.Create(user);
        var provider = new PermissionProvider(repository, new MemoryCache(new MemoryCacheOptions()));

        Assert.True((await provider.GetAsync(user.Id, default))!.Permissions.HasAnywhere(CompaniesView.PermissionKey!));
        user.Deactivate();
        Assert.NotNull(await provider.GetAsync(user.Id, default));   // هنوز از کش

        provider.Invalidate([user.Id]);
        Assert.Null(await provider.GetAsync(user.Id, default));      // کاربر غیرفعال
        Assert.Equal(2, FakeUsers.Loads);
    }

    // ── منو ─────────────────────────────────────────────────────

    [Fact]
    public void M1_menu_shows_only_visible_rows_whose_key_the_user_has()
    {
        var rows = new List<PanelMenuRow>
        {
            new(1, null, "مدیریت شرکت‌ها", null, "/companies", null, false, "facility.companies.view"),
            new(2, 1, "ثبت شرکت", null, null, null, true, "facility.companies.create"),          // دکمه، منو نیست
            new(3, null, "پرسنل شرکت", null, "/personnel", null, false, "facility.personnel.view"),
            new(4, null, "مدیریت مشتریان", null, "/customers", null, false, null),               // منوی فعلی پروژه
            new(5, null, "گروه", null, null, null, false, null),
            new(6, 5, "داشبورد", null, "/dashboard", null, false, "facility.dashboard.view"),
        };
        var view = Menu("facility.companies.view", isInternal: false);
        var create = Menu("facility.companies.create");
        var dashboard = Menu("facility.dashboard.view", isInternal: false);
        var permissions = EffectivePermissions.Build(UserWith(Role("r", AccessScopeType.Global, view, create, dashboard)));

        var menu = PanelMenuBuilder.Build(rows, permissions);

        Assert.Equal(new[] { 1, 5 }, menu.Select(m => m.Id));
        Assert.Empty(menu[0].Children);                       // ردیف داخلی نمایش داده نمی‌شود
        Assert.Equal(6, Assert.Single(menu[1].Children).Id);  // گروه بدون کلید فقط با فرزند دیدنی
    }

    // ── fakeها (DispatchProxy تا با interface واقعی پکیج هم کامپایل شود) ──

    private sealed class FakeRoles(params RoleEntity[] roles) : IPanelRoleRepository
    {
        public Task<RoleEntity?> GetForUpdateAsync(int id, int kind, CancellationToken cancellationToken) =>
            Task.FromResult(roles.FirstOrDefault(r => r.Id == id));
        public Task<IReadOnlyList<RoleEntity>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<RoleEntity>>(roles.Where(r => ids.Contains(r.Id)).ToList());
        public Task<bool> TitleExistsAsync(int kind, string title, int? excludeId, CancellationToken cancellationToken) => Task.FromResult(false);
        public Task AddAsync(RoleEntity role, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    public class FakeRedis : DispatchProxy
    {
        private readonly Dictionary<string, string> _items = new();

        public static IRedisCacheManager Create() => DispatchProxy.Create<IRedisCacheManager, FakeRedis>();

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method?.Name)
            {
                case "Read": return _items.TryGetValue((string)args![0]!, out var v) ? v : null;
                case "Write": _items[(string)args![0]!] = (string)args[1]!; return null;
                case "Remove": _items.Remove((string)args![0]!); return null;
                default: return method?.ReturnType.IsValueType == true ? Activator.CreateInstance(method.ReturnType) : null;
            }
        }
    }

    public class FakeUsers : DispatchProxy
    {
        public static int Loads;
        private PanelUserEntity _user = null!;

        public static IPanelUserRepository Create(PanelUserEntity user)
        {
            Loads = 0;
            var proxy = DispatchProxy.Create<IPanelUserRepository, FakeUsers>();
            ((FakeUsers)(object)proxy)._user = user;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            if (method?.Name == nameof(IPanelUserRepository.GetWithPermissionsAsync))
            {
                Loads++;
                return Task.FromResult<PanelUserEntity?>((int)args![0]! == _user.Id ? _user : null);
            }
            throw new NotSupportedException(method?.Name);
        }
    }
}
