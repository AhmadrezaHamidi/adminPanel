using AdminPanel.E2E.Domain;
using AdminPanel.E2E.Infrastructure;
using AdminPanel.E2E.Questions;
using AdminPanel.E2E.Screenplay;
using AdminPanel.E2E.Tasks;
using Xunit.Abstractions;

namespace AdminPanel.E2E.Scenarios;

/// <summary>
/// سه کار نوشتنی اصلی (ثبت شرکت، معرفی پرسنل، ثبت و تأیید وام) برای ۴ نقش غیرادمین، مطابق ماتریس
/// <c>identityservice/Database/05_seed_facility_permissions.sql</c>: هر نقش فقط کار خودش را می‌کند و بقیه 403 می‌گیرند
/// (یا 404 وقتی رکورد بیرون از دامنهٔ شعبه/شرکت اوست) و دیتابیس دست نمی‌خورد.
/// </summary>
public sealed class NonAdminWriteScenarios(PanelEnvironment environment, ITestOutputHelper output) : ScenarioBase(environment, output)
{
    protected override string ActorTitle => "نقش‌های غیرادمین — کارهای نوشتنی";

    [Scenario]
    public Task Only_the_branch_user_registers_companies() => Scenario("ثبت شرکت فقط با کاربر شعبه؛ مدیر شرکت، منابع انسانی و شعبهٔ دیجیتال 403", async () =>
    {
        var manager = await Cast.SignedIn(PanelRole.CompanyManager);
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);
        var digital = await Cast.SignedIn(PanelRole.DigitalBranch);

        await When("مدیر شرکت سعی می‌کند شرکت ثبت کند", manager.Does(RegisterCompany.Using(CompanyBuilder.ACompany(RunTag + "m").WithPlans(1))));
        await Then("403 و چیزی ذخیره نمی‌شود", manager.Sees(outcome => outcome.WasForbidden()));
        await When("منابع انسانی سعی می‌کند شرکت ثبت کند", hr.Does(RegisterCompany.Using(CompanyBuilder.ACompany(RunTag + "h").WithPlans(1))));
        await Then("403 و چیزی ذخیره نمی‌شود", hr.Sees(outcome => outcome.WasForbidden()));
        await When("شعبهٔ دیجیتال سعی می‌کند شرکت ثبت کند (Q2)", digital.Does(RegisterCompany.Using(CompanyBuilder.ACompany(RunTag + "g").WithPlans(1))));
        await Then("403 و چیزی ذخیره نمی‌شود", digital.Sees(outcome => outcome.WasForbidden()));
    });

    [Scenario]
    public Task Company_manager_introduces_personnel_of_its_own_company_only() => Scenario("مدیر شرکت خودش پرسنل معرفی می‌کند (Q3)، ولی نه برای شرکت دیگر", async () =>
    {
        var manager = await Cast.SignedIn(PanelRole.CompanyManager);
        var person = PersonnelBuilder.APerson(RunTag, 21);

        await Given("مدیر شرکت آلفا را انتخاب کرده", manager.Does(LoadCompany.FromLookup()));
        await When("یک نفر با کد ملی معتبر معرفی می‌کند", manager.Does(IntroducePersonnel.ToTheLoadedCompany(person)));
        await Then("یک ردیف پرسنل برای همان شرکت ثبت می‌شود", manager.Sees(outcome =>
        {
            var row = outcome.Succeeded().Inserted("facility.Personnel", 1).Single();
            row.Value("NationalCode").Should().Be(person.NationalCode);
            row.Value("CompanyId").Should().Be(Notes.CompanyOf(manager).ToString());
        }));
        await When("همان مدیر سعی می‌کند به شرکت گاما (۳) پرسنل معرفی کند",
            manager.Does(IntroducePersonnel.ToCompany(3, PersonnelBuilder.APerson(RunTag, 22))));
        await Then("بیرون از دامنه: 403/404 و چیزی ذخیره نمی‌شود", manager.Sees(outcome => outcome.WasDeniedOrHidden()));
    });

    [Scenario]
    public Task Digital_branch_neither_introduces_personnel_nor_requests_loans() => Scenario("شعبهٔ دیجیتال (فقط مشاهده) پرسنل معرفی نمی‌کند و وام ثبت نمی‌کند", async () =>
    {
        var digital = await Cast.SignedIn(PanelRole.DigitalBranch);

        await Given("شرکت آلفا را انتخاب کرده", digital.Does(LoadCompany.Named("آلفا")));
        await When("سعی می‌کند پرسنل معرفی کند", digital.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 23))));
        await Then("403 و چیزی ذخیره نمی‌شود", digital.Sees(outcome => outcome.WasForbidden()));
        await When("سعی می‌کند برای پرسنل نمونهٔ ۱ وام ثبت کند", digital.Does(RequestLoan.For(10_000_000, 1)));
        await Then("403 و چیزی ذخیره نمی‌شود", digital.Sees(outcome => outcome.WasForbidden()));
    });

    [Scenario]
    public Task HR_requests_a_loan_that_only_the_company_manager_can_decide() => Scenario("منابع انسانی وام ثبت می‌کند؛ فقط مدیر شرکت در صف خودش می‌بیند و تصمیم می‌گیرد", async () =>
    {
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);
        var manager = await Cast.SignedIn(PanelRole.CompanyManager);
        var otherManager = await Cast.SignedIn(PanelRole.OtherCompanyManager);
        var branch = await Cast.SignedIn(PanelRole.BranchUser);

        await Given("منابع انسانی یک نفر معرفی کرده و مدیر تأییدش کرده",
            hr.Does(LoadCompany.FromLookup()),
            hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 24))),
            hr.Sees(o => o.Succeeded()),
            manager.Does("تأیید پرسنل", a => DecideOnPersonnel.Approve(Notes.PersonnelOf(hr).ToArray()).PerformAs(a)),
            manager.Sees(o => o.Succeeded()));

        await When("منابع انسانی برای او وام ثبت می‌کند", hr.Does("ثبت وام", a => RequestLoan.For(10_000_000, Notes.PersonnelOf(a).ToArray()).PerformAs(a)));
        await Then("یک درخواست «در انتظار مدیر» (1) ثبت می‌شود", hr.Sees(outcome =>
            outcome.Succeeded().Inserted("facility.LoanRequests", 1).Single().Value("Status").Should().Be(((int)LoanStatus.PendingManager).ToString())));
        var request = Notes.LoansOf(hr).Single();

        await And("درخواست در صف مدیر شرکت هست (Q12: درخواست منابع انسانی برای مدیر دیده می‌شود)", manager.Sees(async a =>
            (await a.AsksFor(TheVisibleIds.In("ManagerApprovals?pageSize=100"))).Should().Contain(request)));
        await When("منابع انسانی سعی می‌کند خودش در صف مدیر تأیید بزند", hr.Does(DecideOnLoans.Approve(ApprovalStage.Manager, request)));
        await Then("403 — تأیید مرحلهٔ مدیر با منابع انسانی نیست", hr.Sees(outcome => outcome.WasForbidden()));
        await When("کاربر شعبه سعی می‌کند مرحلهٔ مدیر را تأیید کند", branch.Does(DecideOnLoans.Approve(ApprovalStage.Manager, request)));
        await Then("403", branch.Sees(outcome => outcome.WasForbidden()));
        await When("مدیر شرکت دیگر (گاما) سعی می‌کند همین درخواست را تأیید کند", otherManager.Does(DecideOnLoans.Approve(ApprovalStage.Manager, request)));
        await Then("بیرون از دامنه: رد و بدون تغییر دیتابیس", otherManager.Sees(outcome =>
        {
            outcome.Response.IsSuccess.Should().BeFalse($"{outcome.Title}: مدیر گاما نباید درخواست آلفا را تأیید کند — {outcome.Response.Describe()}");
            ((int)outcome.Response.Status).Should().BeLessThan(500);
            outcome.DidNotTouch("facility.LoanRequests");
        }));
        await And("درخواست هنوز «در انتظار مدیر» است", hr.Sees(async a =>
            (await a.AsksFor(TheLoanStatus.Of(request))).Should().Be(LoanStatus.PendingManager)));
    });

    [Scenario]
    public Task Credit_approval_belongs_to_the_branch_of_the_company() => Scenario("تأیید اعتبارات فقط با کاربر شعبهٔ همان شرکت؛ مدیر، منابع انسانی، دیجیتال و شعبهٔ دیگر رد می‌شوند", async () =>
    {
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);
        var manager = await Cast.SignedIn(PanelRole.CompanyManager);
        var branch = await Cast.SignedIn(PanelRole.BranchUser);
        var otherBranch = await Cast.SignedIn(PanelRole.OtherBranchUser);
        var digital = await Cast.SignedIn(PanelRole.DigitalBranch);

        await Given("درخواست وامی که مدیر تأیید کرده و «در انتظار اعتبارات» است",
            hr.Does(LoadCompany.FromLookup()),
            hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 25))),
            hr.Sees(o => o.Succeeded()),
            manager.Does("تأیید پرسنل", a => DecideOnPersonnel.Approve(Notes.PersonnelOf(hr).ToArray()).PerformAs(a)),
            manager.Sees(o => o.Succeeded()),
            manager.Does(LoadCompany.FromLookup()),
            manager.Does("ثبت وام", a => RequestLoan.For(11_000_000, Notes.PersonnelOf(hr).ToArray()).PerformAs(a)),
            manager.Sees(o => o.Succeeded()),
            manager.Does("تأیید مدیر", a => DecideOnLoans.Approve(ApprovalStage.Manager, Notes.LoansOf(a).ToArray()).PerformAs(a)),
            manager.Sees(o => o.Succeeded()));
        var request = Notes.LoansOf(manager).Single();

        await When("مدیر شرکت سعی می‌کند تأیید اعتبارات بزند", manager.Does(DecideOnLoans.Approve(ApprovalStage.Credit, request)));
        await Then("403", manager.Sees(outcome => outcome.WasForbidden()));
        await When("منابع انسانی سعی می‌کند تأیید اعتبارات بزند", hr.Does(DecideOnLoans.Approve(ApprovalStage.Credit, request)));
        await Then("403", hr.Sees(outcome => outcome.WasForbidden()));
        await When("شعبهٔ دیجیتال سعی می‌کند تأیید اعتبارات بزند (Q8)", digital.Does(DecideOnLoans.Approve(ApprovalStage.Credit, request)));
        await Then("403", digital.Sees(outcome => outcome.WasForbidden()));
        await When("کاربر شعبهٔ دیگر (۱۵۰۰۰۳) سعی می‌کند تأیید بزند", otherBranch.Does(DecideOnLoans.Approve(ApprovalStage.Credit, request)));
        await Then("بیرون از دامنهٔ شعبه: رد و بدون تغییر دیتابیس", otherBranch.Sees(outcome =>
        {
            outcome.Response.IsSuccess.Should().BeFalse($"{outcome.Title}: شعبهٔ دیگر نباید درخواست شعبهٔ ۱۵۰۰۰۲ را تأیید کند — {outcome.Response.Describe()}");
            ((int)outcome.Response.Status).Should().BeLessThan(500);
            outcome.DidNotTouch("facility.LoanRequests");
        }));

        await When("کاربر شعبهٔ همان شرکت با پیوست تأیید می‌زند", branch.Does(DecideOnLoans.Approve(ApprovalStage.Credit, request)));
        await Then("درخواست از «در انتظار اعتبارات» بیرون می‌رود (تأییدشده یا در انتظار دیجیتال)", branch.Sees(outcome =>
        {
            outcome.Succeeded();
            outcome.Changes.Row("facility.LoanRequests", request)!.Changed["Status"].After
                .Should().BeOneOf(((int)LoanStatus.Approved).ToString(), ((int)LoanStatus.PendingDigital).ToString());
        }));
    });
}

/// <summary>
/// سناریوهای آماده برای کارهایی که همین حالا ایجنت‌های دیگر می‌سازند؛ تا آماده شدن Skip می‌مانند.
/// بعد از ادغام: Skip را بردار و بدنه را با Taskهای واقعی پر کن.
/// </summary>
public sealed class PendingFeatureScenarios(PanelEnvironment environment, ITestOutputHelper output) : ScenarioBase(environment, output)
{
    protected override string ActorTitle => "در انتظار پیاده‌سازی";

    private const string Q14Pending = "در انتظار: صف و سوییچ «تأیید شعبهٔ دیجیتال» (Q14) در حال ساخت است.";
    private const string IdempotencyPending = "در انتظار: Idempotency-Key ثبت درخواست وام در حال ساخت است؛ DB محلی هم باید با ستون IdempotencyHash بازسازی شود.";

    /// <summary>
    /// Q14: ادمین مرحلهٔ دیجیتال را در اطلاعات پایه روشن می‌کند ← تأیید اعتبارات شعبه درخواست را «در انتظار دیجیتال» (5) می‌برد ←
    /// شعبهٔ دیجیتال در DigitalApprovals می‌بیند و تأیید می‌کند ← «تأییدشده» (7). کاربر شعبه نمی‌تواند این مرحله را تصمیم بگیرد (Q9).
    /// </summary>
    [Scenario(Skip = Q14Pending)]
    public Task Q14_digital_step_switch_routes_credit_approved_loans_to_digital() => Scenario("Q14 — با روشن شدن مرحلهٔ دیجیتال، وام بعد از اعتبارات به صف دیجیتال می‌رود", () => Task.CompletedTask);

    /// <summary>
    /// Idempotency-Key: دو POST با یک کلید ← یک دسته و یک بار رزرو اعتبار، پاسخ دوم همان نتیجه (replay)؛
    /// همان کلید با بدنهٔ دیگر ← 4xx بدون ثبت؛ کلید کاربر دیگر جداست.
    /// </summary>
    [Scenario(Skip = IdempotencyPending)]
    public Task Loan_request_with_the_same_idempotency_key_is_created_once() => Scenario("ارسال دوبارهٔ درخواست وام با یک Idempotency-Key فقط یک بار ثبت می‌شود", () => Task.CompletedTask);
}
