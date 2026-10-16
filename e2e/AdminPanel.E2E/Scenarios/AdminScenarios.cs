using AdminPanel.E2E.Abilities;
using AdminPanel.E2E.Domain;
using AdminPanel.E2E.Infrastructure;
using AdminPanel.E2E.Questions;
using AdminPanel.E2E.Screenplay;
using AdminPanel.E2E.Tasks;
using Xunit.Abstractions;

namespace AdminPanel.E2E.Scenarios;

/// <summary>Actor: ادمین (مدیر سامانه — سراسری).</summary>
public sealed class AdminScenarios(PanelEnvironment environment, ITestOutputHelper output) : ScenarioBase(environment, output)
{
    protected override string ActorTitle => "ادمین";

    private const int CompanyHrRoleId = 5;

    [Scenario]
    public Task Admin_defines_a_company_user_who_can_sign_in_until_deactivated() => Scenario("ادمین کاربر منابع انسانی شرکت آلفا را تعریف می‌کند؛ ورود، ابطال نشست و غیرفعال‌سازی", async () =>
    {
        var admin = await Cast.SignedIn(PanelRole.Admin);
        var user = PanelUserBuilder.AUser(RunTag).WithRole(CompanyHrRoleId, scopeType: 2, scopeId: "1");

        await When("ادمین کاربر تازه با نقش «منابع انسانی» روی شرکت آلفا تعریف می‌کند", admin.Does(CreatePanelUser.From(user)));
        await Then("کاربر، نقش با دامنهٔ شرکت ۱ و لاگ امنیتی ثبت می‌شود؛ رمز خام ذخیره نمی‌شود", admin.Sees(outcome =>
        {
            outcome.Succeeded();
            outcome.Inserted("identity.PanelUser", 1).Single().Value("UserName").Should().BeEquivalentTo(user.UserName);
            var role = outcome.Inserted("identity.PanelUserRole", 1).Single();
            role.Value("RoleId").Should().Be(CompanyHrRoleId.ToString());
            role.Value("ScopeType").Should().Be("2");
            role.Value("ScopeId").Should().Be("1");
            outcome.Wrote("identity.PanelSecurityAuditLog");
            outcome.Changes.InsertedInto("identity.PanelUser").Single().Value("PasswordHash").Should()
                .NotBe(user.Password, "رمز باید از IPasswordHasher رد شود، نه خام ذخیره شود");
        }));

        var newcomer = Cast.Unsigned(user.UserName, PanelRole.CompanyHr);
        await And("کاربر تازه وارد می‌شود و فقط شرکت آلفا را می‌بیند", newcomer.Sees(async a =>
        {
            (await CallThePanelApi.As(a).SignIn(user.UserName, user.Password)).ShouldSucceed("کاربر تازه باید وارد شود");
            var permissions = await a.AsksFor(ThePermissions.OfTheActor);
            permissions.Should().Contain("facility.personnel.create").And.NotContain("facility.personnel.approve");
            var lookup = await CallThePanelApi.As(a).Get("/api/facility/Companies/Lookup");
            lookup.Items.Select(i => i["id"]!.ToString()).Should().Equal("1");
        }));

        await When("ادمین همهٔ نشست‌های او را باطل می‌کند", admin.Does(RevokePanelUserSessions.OfRememberedUser()));
        await Then("نشست قبلی کاربر دیگر پذیرفته نمی‌شود (401)", newcomer.Sees(async a =>
            (await a.AsksFor(TheStatusCode.Of("/api/admin/Authentication/Me"))).Should().Be(401)));

        await When("ادمین کاربر را غیرفعال می‌کند", admin.Does(SetPanelUserActive.Deactivate()));
        await Then("IsActive در دیتابیس 0 می‌شود و کاربر دیگر نمی‌تواند وارد شود", admin.Sees(async a =>
        {
            Notes.LastOutcomeOf(a).Succeeded().UpdatedTo("identity.PanelUser", a.Recall<int>(Notes.PanelUserId), "IsActive", false);
            var again = Cast.Unsigned(user.UserName + "#2", PanelRole.CompanyHr);
            (await CallThePanelApi.As(again).SignIn(user.UserName, user.Password)).IsSuccess.Should().BeFalse("کاربر غیرفعال نباید وارد شود");
        }));
    });

    [Scenario]
    public Task Admin_adds_and_removes_a_reason_softly() => Scenario("ادمین دلیل تازه اضافه و سپس حذف (نرم) می‌کند", async () =>
    {
        var admin = await Cast.SignedIn(PanelRole.Admin);
        var title = $"دلیل آزمون E2E {RunTag}";

        await When("دلیل ردِ وام تازه اضافه می‌کند", admin.Does(AddReason.OfType(2, title)));
        await Then("ردیف فعال با همان عنوان و نوع ثبت می‌شود", admin.Sees(outcome =>
        {
            var row = outcome.Succeeded().Inserted("facility.Reasons", 1).Single();
            row.Value("Title").Should().Be(title);
            row.Value("Type").Should().Be("2");
            row.Value("IsActive").Should().Be("1");
        }));
        await When("همان دلیل را حذف می‌کند", admin.Does(RemoveReason.Remembered()));
        await Then("ردیف می‌ماند ولی غیرفعال می‌شود (حذف نرم)", admin.Sees(outcome =>
        {
            outcome.Succeeded().UpdatedTo("facility.Reasons", admin.Recall<int>(Notes.ReasonId), "IsActive", false);
            outcome.Changes.DeletedFrom("facility.Reasons").Should().BeEmpty();
        }));
    });

    [Scenario]
    public Task Admin_soft_deletes_a_company() => Scenario("ادمین شرکت را حذف نرم می‌کند؛ کاربر شعبه اجازهٔ حذف ندارد", async () =>
    {
        var admin = await Cast.SignedIn(PanelRole.Admin);
        var branch = await Cast.SignedIn(PanelRole.BranchUser);

        await Given("کاربر شعبه یک شرکت تازه ثبت کرده", branch.Does(RegisterCompany.Using(CompanyBuilder.ACompany(RunTag + "x").WithPlans(1))), branch.Sees(o => o.Succeeded()));
        var company = Notes.CompanyOf(branch);

        await When("کاربر شعبه سعی می‌کند حذفش کند", branch.Does(RemoveTheCompany.WithId(company, "نباید حذف شود")));
        await Then("403", branch.Sees(outcome => outcome.WasForbidden()));
        await When("ادمین حذفش می‌کند", admin.Does(RemoveTheCompany.WithId(company, "سناریوی E2E")));
        await Then("وضعیت «حذف‌شده» (4) می‌شود و ردیف باقی می‌ماند", admin.Sees(outcome =>
        {
            outcome.Succeeded().UpdatedTo("facility.Companies", company, "Status", 4);
            outcome.Changes.DeletedFrom("facility.Companies").Should().BeEmpty();
        }));
    });

    [Scenario]
    public Task Admin_sees_everything_in_the_menu() => Scenario("منوی ادمین همهٔ ۹ تب را دارد", async () =>
    {
        var admin = await Cast.SignedIn(PanelRole.Admin);

        await When("منو را می‌خواند", admin.Does(Open.Page("/api/admin/Authentication/MainMenu")));
        await Then("همهٔ تب‌های پنل هستند", admin.Sees(outcome =>
        {
            var urls = outcome.Succeeded().Response.Data!.AsArray()
                .SelectMany(m => new[] { m! }.Concat(m!["children"]?.AsArray().Select(c => c!) ?? []))
                .Select(m => m["url"]?.ToString()).Where(u => !string.IsNullOrEmpty(u)).ToList();
            // فرانت هر دو نام مسیر را می‌شناسد (pages/routes.tsx): /loans|/loan-allocation و /users|/user-management
            urls.Should().Contain(["/basic-info", "/companies", "/personnel", "/manager-approval", "/credit-approval", "/dashboard", "/change-log"]);
            urls.Should().Contain(u => u == "/loans" || u == "/loan-allocation");
            urls.Should().Contain(u => u == "/users" || u == "/user-management");
        }));
    });
}
