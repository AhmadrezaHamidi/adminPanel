using IdentityService.Application.Common;
using IdentityService.Application.Contracts.Authentication;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetPanelMenu;
using IdentityService.Domain.Authorization;
using static IdentityService.Application.Tests.Build;
using F = IdentityService.Domain.Authorization.FacilityPermissionKeys;

namespace IdentityService.Application.Tests.Common;

public class PanelMenuBuilderTests
{
    private static PanelMenuRow Row(int id, string key, int? parent = null, int sort = 0, bool keyActive = true) =>
        new(id, parent, "tab" + id, null, "/t" + id, null, sort, key, keyActive);

    private static readonly PanelMenuRow[] Tabs =
    [
        Row(1, F.BasicInfoView, sort: 1),
        Row(2, F.CompaniesView, sort: 2),
        Row(3, F.PersonnelView, sort: 3),
        Row(4, F.LoansView, sort: 4),
        Row(5, F.CreditApprovalView, sort: 5),
        Row(6, F.DashboardView, sort: 6),
        Row(7, AdminPermissionKeys.UsersRead, sort: 7),
        Row(8, F.AuditView, sort: 8),
    ];

    private static int[] Visible(params string[] keys) =>
        PanelMenuBuilder.Build(Tabs, Actor(1, keys).Permissions).Select(m => m.Id).ToArray();

    [Fact]
    public void Each_role_sees_only_its_tabs_in_order()
    {
        // کاربر شعبه طبق ماتریس: شرکت‌ها، تخصیص (R)، تأیید اعتبارات، داشبورد، گزارش
        Assert.Equal(new[] { 2, 4, 5, 6, 8 }, Visible(F.CompaniesView, F.LoansView, F.CreditApprovalView, F.DashboardView, F.AuditView));
        // منابع انسانی: پرسنل و تخصیص وام
        Assert.Equal(new[] { 3, 4 }, Visible(F.PersonnelView, F.LoansView));
        // بدون مجوز: هیچ تبی (کاملاً مخفی)
        Assert.Empty(Visible());
    }

    [Fact]
    public void Menu_without_permission_or_with_inactive_permission_is_hidden()
    {
        PanelMenuRow[] rows = [Row(1, null), Row(2, F.CompaniesView, keyActive: false)];
        Assert.Empty(PanelMenuBuilder.Build(rows, Actor(1, F.CompaniesView).Permissions));
    }

    [Fact]
    public void Group_parent_shown_only_with_visible_child()
    {
        PanelMenuRow[] rows = [Row(1, null), Row(2, F.CompaniesView, parent: 1), Row(3, F.AuditView, parent: 1)];

        var menu = PanelMenuBuilder.Build(rows, Actor(1, F.AuditView).Permissions);

        var parent = Assert.Single(menu);
        Assert.Equal(3, Assert.Single(parent.Children).Id);
        Assert.Empty(PanelMenuBuilder.Build(rows, Actor(1, F.DashboardView).Permissions));
    }

    [Fact]
    public void Branch_scoped_permission_still_shows_tab()
    {
        var actor = ActorFrom(User(1, (Role(AccessScopeType.Branch, F.CompaniesView), AccessScope.ForBranch("B1"))));
        Assert.Equal(2, Assert.Single(PanelMenuBuilder.Build(Tabs, actor.Permissions)).Id);
    }

    [Fact]
    public async Task Handler_uses_current_permissions()
    {
        var m = new Mocks().As(Actor(1, F.DashboardView));
        m.Read.Setup(r => r.GetActiveMenuRowsAsync(default)).ReturnsAsync(Tabs);

        var result = await new GetPanelMenuQueryHandler(m.Current.Object, m.Read.Object).Handle(new GetPanelMenuQuery(), default);

        Assert.Equal(6, Assert.Single(result.Data).Id);
    }
}
