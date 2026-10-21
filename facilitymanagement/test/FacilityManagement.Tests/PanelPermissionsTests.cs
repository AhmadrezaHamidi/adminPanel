using FacilityManagement.Application.Authorization;
using FacilityManagement.Common.Authorization;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Tests;

/// <summary>مدل مجوز Identity (PanelAccess): کلیدهای نقش‌ها + یک دامنه برای همه (سراسری / شعبهٔ خودش / شرکت خودش).</summary>
public class PanelPermissionsTests
{
    private static PanelPermissions P(PanelScopeType scope, string scopeId, params string[] keys) =>
        new PanelPermissions(new PanelAccess(1, "u", "نام", "U1", "150002", "شعبه", scope, scopeId, new HashSet<string>(keys)));

    [Fact]
    public void Branch_user_can_only_act_on_own_branch_companies()
    {
        var p = P(PanelScopeType.Branch, "150002", K.CompaniesView);

        Assert.True(p.Can(K.CompaniesView, FacilityResource.OfCompany("150002", "7")));
        Assert.False(p.Can(K.CompaniesView, FacilityResource.OfCompany("150003", "8")));
        Assert.False(p.Can(K.CompaniesView, FacilityResource.None));
        Assert.True(p.HasAnywhere(K.CompaniesView));
    }

    [Fact]
    public void Company_user_is_limited_to_own_company_even_in_same_branch()
    {
        var p = P(PanelScopeType.Company, "7", K.PersonnelView);

        Assert.True(p.Can(K.PersonnelView, FacilityResource.OfCompany("150002", "7")));
        Assert.False(p.Can(K.PersonnelView, FacilityResource.OfCompany("150002", "9")));
    }

    [Fact]
    public void Missing_key_is_denied_everywhere()
    {
        var p = P(PanelScopeType.Global, null, K.LoansView);
        Assert.False(p.HasAnywhere(K.LoansCancel));
        Assert.False(p.Can(K.LoansCancel, FacilityResource.OfCompany("1", "7")));
        Assert.True(p.ScopeFor(K.LoansCancel).IsEmpty);
    }

    [Fact]
    public void CanOn_helper_uses_company_branch_and_id()
    {
        var user = FacilityPanelUser.From(new PanelAccess(1, "u", "نام", "U1", "150002", "شعبه", PanelScopeType.Branch, "150002",
            new HashSet<string> { K.CreditApprovalApprove }));

        Assert.True(user.CanOn(K.CreditApprovalApprove, "150002", 7L));
        Assert.False(user.CanOn(K.CreditApprovalApprove, "150009", 7L));
        Assert.Equal("150002", user.ToRegistrar().BranchCode);
    }
}

public class FacilityScopeFilterTests
{
    private sealed record Company(long Id, string BranchCode, string Name);

    private static readonly Company[] Data =
    {
        new Company(1, "B1", "a"), new Company(2, "B1", "b"), new Company(3, "B2", "c"), new Company(4, "B3", "d"),
    };

    private static long[] Visible(PanelScopeType scope, string scopeId, params string[] keys) =>
        new PanelPermissions(new PanelAccess(1, "u", null, null, null, null, scope, scopeId, new HashSet<string>(keys)))
            .ScopeFor(FacilityPermissionKeys.CompaniesView)
            .Apply(Data.AsQueryable(), c => c.BranchCode, c => c.Id.ToString())
            .Select(c => c.Id).OrderBy(x => x).ToArray();

    [Fact]
    public void Global_sees_all() =>
        Assert.Equal(new long[] { 1, 2, 3, 4 }, Visible(PanelScopeType.Global, null, FacilityPermissionKeys.CompaniesView));

    [Fact]
    public void Branch_scope_sees_own_branch() =>
        Assert.Equal(new long[] { 1, 2 }, Visible(PanelScopeType.Branch, "B1", FacilityPermissionKeys.CompaniesView));

    [Fact]
    public void Company_scope_sees_own_company() =>
        Assert.Equal(new long[] { 4 }, Visible(PanelScopeType.Company, "4", FacilityPermissionKeys.CompaniesView));

    [Fact]
    public void No_key_or_missing_scope_id_sees_nothing()
    {
        Assert.Empty(Visible(PanelScopeType.Global, null));
        Assert.Empty(Visible(PanelScopeType.Branch, null, FacilityPermissionKeys.CompaniesView));
    }
}

public class FacilityPermissionKeysParityTests
{
    private static string[] Keys(Type t) => t.GetFields()
        .Where(f => f.IsLiteral && f.FieldType == typeof(string))
        .Select(f => (string)f.GetRawConstantValue()).OrderBy(x => x).ToArray();

    [Fact]
    public void Every_key_is_seeded_in_sql_02()
    {
        // ریشهٔ ریپو (کنار facilitymanagement/): اسکریپت‌های Identity در identityservice/Database/ هستند، نه Database/ این سرویس
        var root = AppContext.BaseDirectory;
        while (root != null && !File.Exists(Path.Combine(root, "facilitymanagement", "FacilityManagement.sln"))) root = Path.GetDirectoryName(root);
        Assert.NotNull(root);
        var sql = File.ReadAllText(Path.Combine(root, "identityservice", "Database", "02_panel_access_seed.sql"));
        foreach (var key in Keys(typeof(FacilityPermissionKeys)))
            // ادمین همهٔ کلیدهای کاتالوگ را با یک SELECT می‌گیرد، پس کلید فقط-ادمین (مثل audit.restore) یک بار می‌آید
            Assert.True(sql.Contains($"'{key}'"), $"{key} باید در کاتالوگ ۰۲ باشد");
    }
}
