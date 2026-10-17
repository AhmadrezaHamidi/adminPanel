using AdminPanel.E2E.Abilities;
using AdminPanel.E2E.Abilities.Database;
using AdminPanel.E2E.Infrastructure;
using AdminPanel.E2E.Questions;
using AdminPanel.E2E.Screenplay;
using static AdminPanel.E2E.Abilities.CallThePanelApi;
using Xunit.Abstractions;

namespace AdminPanel.E2E.Scenarios;

/// <summary>
/// ورود هر هفت کاربر نمونه روی سرویس واقعی: پاسخ، لاگ امنیتی، LastLoginAt، و هم‌خوانی Me (نسخهٔ مجوز و کلیدها) با دیتابیس.
/// سناریوهای منفی: رمز غلط، کپچای غلط، کپچای مصرف‌شده، بدون نشست، خروج.
/// </summary>
public sealed class LoginScenarios(PanelEnvironment environment, ITestOutputHelper output) : ScenarioBase(environment, output)
{
    protected override string ActorTitle => "ورود (همهٔ نقش‌ها)";

    [Scenario] public Task Admin_signs_in() => SignInScenario(PanelRole.Admin);
    [Scenario] public Task Digital_branch_signs_in() => SignInScenario(PanelRole.DigitalBranch);
    [Scenario] public Task Branch_user_signs_in() => SignInScenario(PanelRole.BranchUser);
    [Scenario] public Task Other_branch_user_signs_in() => SignInScenario(PanelRole.OtherBranchUser);
    [Scenario] public Task Company_manager_signs_in() => SignInScenario(PanelRole.CompanyManager);
    [Scenario] public Task Other_company_manager_signs_in() => SignInScenario(PanelRole.OtherCompanyManager);
    [Scenario] public Task Company_hr_signs_in() => SignInScenario(PanelRole.CompanyHr);

    private Task SignInScenario(PanelRole role) => Scenario($"{role.PersianTitle} ({role.DevUserName}) با رمز و کپچای درست وارد می‌شود؛ Me با دیتابیس یکی است و خروج نشست را می‌بندد", async () =>
    {
        var actor = Cast.Unsigned(role.DevUserName, role);
        var api = CallThePanelApi.As(actor);
        var db = TraceTheDatabase.As(actor);
        ApiResponse? login = null;
        DatabaseChanges? changes = null;

        await When("با کپچای توسعه وارد می‌شود", actor.Does("ورود", async _ =>
            changes = await db.WhileDoing($"{role.DevUserName}: ورود", async () => login = await api.SignIn(role.DevUserName, role.DevUserName))));

        await Then("ورود موفق است و دقیقاً یک لاگ «Login.Succeeded» برای همین کاربر ثبت می‌شود", actor.Does("بررسی ورود", _ =>
        {
            login!.ShouldSucceed($"{role} باید وارد شود");
            login.Data?["token"].Should().BeNull("توکن فقط در کوکی HttpOnly است، نه بدنه");
            var audit = changes!.InsertedInto("identity.PanelSecurityAuditLog").ToList();
            audit.Should().ContainSingle($"یک رویداد امنیتی برای ورود:{System.Environment.NewLine}{changes}")
                .Which.Value("Action").Should().Be("Login.Succeeded");
            return Task.CompletedTask;
        }));

        await And("Me همان کاربر است، نسخهٔ مجوزش با PanelUser.PermissionVersion یکی است و LastLoginAt پر شده", actor.Does("بررسی Me و دیتابیس", async _ =>
        {
            var me = (await api.Get($"{Admin}/Authentication/Me")).ShouldSucceed("Me بعد از ورود").Data!;
            var stored = (await db.Identity.Query("PanelUser", "UserName = @u", ("@u", role.DevUserName))).Single();

            me["userName"]!.ToString().Should().Be(role.DevUserName);
            me["id"]!.ToString().Should().Be(stored["Id"]);
            me["permissionVersion"]!.ToString().Should().Be(stored["PermissionVersion"], "نسخهٔ مجوز Me باید با دیتابیس هم‌خوان باشد، وگرنه کش مجوز کهنه است");
            stored["LastLoginAt"].Should().NotBeNullOrEmpty("TouchLastLoginAsync باید زمان ورود را بنویسد");
            me["roles"]!.AsArray().Should().NotBeEmpty($"{role} باید حداقل یک نقش داشته باشد");
            audit(changes!).Value("TargetId").Should().Be(stored["Id"]);

            var activeKeys = (await db.Identity.Query("Permission", "IsActive = 1")).Select(r => r["Key"]).ToHashSet();
            var meKeys = me["permissions"]!.AsArray().Select(p => p!["key"]!.ToString()).ToList();
            meKeys.Should().NotBeEmpty($"{role} باید حداقل یک مجوز داشته باشد");
            meKeys.Should().OnlyContain(k => activeKeys.Contains(k), "هر کلید Me باید در کاتالوگ مجوزهای فعال باشد");
        }));

        await When("خارج می‌شود", actor.Does("خروج", async _ => (await api.Post($"{Admin}/Authentication/Logout")).ShouldSucceed("خروج")));
        await Then("نشست قبلی دیگر پذیرفته نمی‌شود (401)", actor.Does("Me بعد از خروج", async a =>
            (await a.AsksFor(TheStatusCode.Of($"{Admin}/Authentication/Me"))).Should().Be(401)));
    });

    private static RowChange audit(DatabaseChanges changes) => changes.InsertedInto("identity.PanelSecurityAuditLog").Single();

    [Scenario]
    public Task Wrong_password_is_rejected_audited_and_creates_no_session() => Scenario("رمز غلط رد می‌شود، «Login.Failed» ثبت می‌شود و نشستی ساخته نمی‌شود", async () =>
    {
        var actor = Cast.Unsigned("hr.alfa", PanelRole.CompanyHr);
        var api = CallThePanelApi.As(actor);
        var db = TraceTheDatabase.As(actor);
        var versionBefore = (await db.Identity.Query("PanelUser", "UserName = @u", ("@u", "hr.alfa"))).Single()["PermissionVersion"];
        ApiResponse? login = null;
        DatabaseChanges? changes = null;

        await When("با رمز غلط وارد می‌شود", actor.Does("ورود رمز غلط", async _ =>
            changes = await db.WhileDoing("hr.alfa: ورود با رمز غلط", async () => login = await api.SignIn("hr.alfa", "Wrong@Pass1"))));

        await Then("رد می‌شود و فقط یک لاگ «Login.Failed» ثبت می‌شود", actor.Does("بررسی رد", _ =>
        {
            login!.ShouldBeRejected("رمز غلط");
            audit(changes!).Value("Action").Should().Be("Login.Failed");
            changes!.All.Where(c => !c.Table.EndsWith("PanelSecurityAuditLog")).Should().BeEmpty("ورود ناموفق نباید دادهٔ دیگری بنویسد");
            return Task.CompletedTask;
        }));

        await And("Me بدون نشست 401 است و نسخهٔ مجوز دست نخورده", actor.Does("بررسی بدون نشست", async a =>
        {
            (await a.AsksFor(TheStatusCode.Of($"{Admin}/Authentication/Me"))).Should().Be(401);
            (await db.Identity.Query("PanelUser", "UserName = @u", ("@u", "hr.alfa"))).Single()["PermissionVersion"].Should().Be(versionBefore);
        }));
    });

    [Scenario]
    public Task Wrong_captcha_is_rejected_and_audited() => Scenario("کپچای غلط رد می‌شود و دلیلش «captcha» در لاگ امنیتی می‌آید", async () =>
    {
        var actor = Cast.Unsigned("branch2", PanelRole.OtherBranchUser);
        var api = CallThePanelApi.As(actor);
        var db = TraceTheDatabase.As(actor);
        ApiResponse? login = null;
        DatabaseChanges? changes = null;

        await When("رمز درست با کپچای غلط می‌فرستد", actor.Does("ورود کپچای غلط", async _ =>
        {
            var captcha = (await api.Get($"{Admin}/Authentication/Generate")).ShouldSucceed("کپچا").Data!;
            changes = await db.WhileDoing("branch2: کپچای غلط", async () => login = await api.Post($"{Admin}/Authentication/Login",
                new { username = "branch2", password = "branch2", captchaToken = captcha["token"]!.ToString(), captchaValue = "zzzz-wrong" }));
        }));

        await Then("رد می‌شود و لاگ «Login.Failed» با دلیل captcha ثبت می‌شود", actor.Does("بررسی", _ =>
        {
            login!.ShouldBeRejected("کپچای غلط");
            var row = audit(changes!);
            row.Value("Action").Should().Be("Login.Failed");
            row.Value("AfterJson").Should().Contain("captcha");
            return Task.CompletedTask;
        }));
    });

    [Scenario]
    public Task Captcha_works_only_once() => Scenario("کپچا یک‌بارمصرف است: بار دوم با همان کپچا رد می‌شود", async () =>
    {
        var actor = Cast.Unsigned("manager3", PanelRole.OtherCompanyManager);
        var api = CallThePanelApi.As(actor);
        ApiResponse? first = null, second = null;

        await When("دو بار پشت سر هم با همان کپچای درست وارد می‌شود", actor.Does("ورود دوباره با کپچای مصرف‌شده", async _ =>
        {
            var captcha = (await api.Get($"{Admin}/Authentication/Generate")).ShouldSucceed("کپچا").Data!;
            var body = new { username = "manager3", password = "manager3", captchaToken = captcha["token"]!.ToString(), captchaValue = captcha["devValue"]!.ToString() };
            first = await api.Post($"{Admin}/Authentication/Login", body);
            second = await api.Post($"{Admin}/Authentication/Login", body);
        }));

        await Then("بار اول موفق و بار دوم رد می‌شود", actor.Does("بررسی", _ =>
        {
            first!.ShouldSucceed("بار اول");
            second!.ShouldBeRejected("کپچا قبلاً مصرف شده");
            return Task.CompletedTask;
        }));
    });

    [Scenario]
    public Task Anonymous_visitor_has_no_session() => Scenario("بدون ورود، Me و داده‌های Facility پاسخ 401 می‌گیرند", async () =>
    {
        var visitor = Cast.Unsigned("ناشناس", PanelRole.BranchUser);

        await Then("هیچ‌کدام بدون نشست باز نمی‌شوند", visitor.Does("بررسی ۴۰۱", async a =>
        {
            (await a.AsksFor(TheStatusCode.Of($"{Admin}/Authentication/Me"))).Should().Be(401);
            (await a.AsksFor(TheStatusCode.Of($"{Facility}/Companies/Lookup"))).Should().Be(401);
        }));
    });
}
