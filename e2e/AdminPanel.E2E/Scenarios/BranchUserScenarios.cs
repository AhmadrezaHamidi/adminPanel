using AdminPanel.E2E.Domain;
using AdminPanel.E2E.Infrastructure;
using AdminPanel.E2E.Questions;
using AdminPanel.E2E.Screenplay;
using AdminPanel.E2E.Tasks;
using Xunit.Abstractions;

namespace AdminPanel.E2E.Scenarios;

/// <summary>Actor: کاربر شعبه (branch — شعبهٔ ۱۵۰۰۰۲).</summary>
public sealed class BranchUserScenarios(PanelEnvironment environment, ITestOutputHelper output) : ScenarioBase(environment, output)
{
    protected override string ActorTitle => "کاربر شعبه";

    [Scenario]
    public Task Branch_registers_a_company_with_its_agreement() => Scenario("کاربر شعبه شرکت تازه با تفاهم‌نامه ثبت می‌کند", async () =>
    {
        var branch = await Cast.SignedIn(PanelRole.BranchUser);
        var company = CompanyBuilder.ACompany(RunTag).WithPlans(1);

        await When("شرکت را با یک طرح و فایل تفاهم‌نامه ثبت می‌کند", branch.Does(RegisterCompany.Using(company)));
        await Then("شرکت فعال روی شعبهٔ خود کاربر، طرح، فایل و لاگ تغییرات ثبت می‌شود", branch.Sees(outcome =>
        {
            outcome.Succeeded();
            var row = outcome.Inserted("facility.Companies", 1).Single();
            row.Value("NationalId").Should().Be(company.NationalId);
            row.Value("Name").Should().Be(company.Name);
            row.Value("Status").Should().Be("1");
            row.Value("BranchCode").Should().Be("150002", "شرکت روی شعبهٔ کاربر ثبت‌کننده می‌نشیند");
            outcome.Inserted("facility.CompanyPlans", 1).Single().Value("PlanId").Should().Be("1");
            outcome.Inserted("facility.Files", 1);
            outcome.Wrote("facility.ChangeLogs");
        }));
        await And("جزئیات شرکت همان چیزی است که ذخیره شد", branch.Sees(async a =>
        {
            var details = (await Abilities.CallThePanelApi.As(a).Get($"/api/facility/Companies/{Notes.CompanyOf(a)}")).ShouldSucceed("جزئیات").Data!;
            details["nationalId"]!.ToString().Should().Be(company.NationalId);
            details["plans"]!.AsArray().Select(p => p!["planId"]!.GetValue<int>()).Should().Equal(1);
        }));
        await And("فایل تفاهم‌نامه بایت‌به‌بایت همان است", branch.Sees(async a =>
        {
            var file = await Abilities.CallThePanelApi.As(a).Get($"/api/facility/Companies/{Notes.CompanyOf(a)}/AgreementFile");
            file.Raw.Should().Equal(SampleFiles.Pdf);
        }));
        await And("کاربر شعبهٔ دیگر این شرکت را نمی‌بیند", branch.Sees(async a =>
        {
            var other = await Cast.SignedIn(PanelRole.OtherBranchUser);
            (await other.AsksFor(TheStatusCode.Of($"/api/facility/Companies/{Notes.CompanyOf(a)}"))).Should().BeOneOf([403, 404]);
        }));
    });

    [Scenario]
    public Task Branch_cannot_register_a_duplicate_or_nameless_company() => Scenario("شرکت تکراری یا بی‌نام ثبت نمی‌شود", async () =>
    {
        var branch = await Cast.SignedIn(PanelRole.BranchUser);
        var company = CompanyBuilder.ACompany(RunTag + "d").WithPlans(1);

        await Given("یک شرکت ثبت شده", branch.Does(RegisterCompany.Using(company)), branch.Sees(o => o.Succeeded()));
        await When("همان شناسهٔ ملی را دوباره ثبت می‌کند",
            branch.Does(RegisterCompany.Using(CompanyBuilder.ACompany(RunTag + "d2").WithNationalId(company.NationalId).WithPlans(1))));
        await Then("رد می‌شود و چیزی ذخیره نمی‌شود", branch.Sees(outcome => outcome.WasRejected()));
        await When("شرکتی بدون نام ثبت می‌کند", branch.Does(RegisterCompany.Using(CompanyBuilder.ACompany(RunTag + "d3").WithoutName().WithPlans(1))));
        await Then("با خطای اعتبارسنجی رد می‌شود", branch.Sees(outcome => outcome.WasRejected()));
    });

    [Scenario]
    public Task Branch_records_a_monthly_average_balance() => Scenario("کاربر شعبه میانگین موجودی ماه را ثبت می‌کند", async () =>
    {
        var branch = await Cast.SignedIn(PanelRole.BranchUser);

        await Given("یک شرکت تازه ثبت کرده", branch.Does(RegisterCompany.Using(CompanyBuilder.ACompany(RunTag + "b").WithPlans(1))), branch.Sees(o => o.Succeeded()));
        await When("میانگین ۵ میلیارد ریال برای اولین ماه ثبت می‌کند", branch.Does(SaveMonthlyAverage.Of(5_000_000_000)));
        await Then("ردیف میانگین با همان مبلغ و ثبت‌کننده ذخیره می‌شود", branch.Sees(outcome =>
        {
            outcome.Succeeded();
            var row = outcome.Changes.In("facility.MonthlyBalances").Should().ContainSingle().Subject;
            (row.Value("Amount") ?? row.Changed["Amount"].After).Should().Be("5000000000");
            row.Row["CompanyId"].Should().Be(Notes.CompanyOf(branch).ToString());
        }));
    });

    [Scenario]
    public Task Branch_cancels_a_company_contract() => Scenario("کاربر شعبه قرارداد شرکت را با نامه لغو می‌کند", async () =>
    {
        var branch = await Cast.SignedIn(PanelRole.BranchUser);

        await Given("یک شرکت تازه ثبت کرده", branch.Does(RegisterCompany.Using(CompanyBuilder.ACompany(RunTag + "c").WithPlans(1))), branch.Sees(o => o.Succeeded()));
        await When("قرارداد را با دلیل و نامه لغو می‌کند", branch.Does(CancelTheContract.Because("سناریوی E2E")));
        await Then("وضعیت شرکت «لغوشده» (2) و یک ردیف لغو با نامه ثبت می‌شود", branch.Sees(outcome =>
        {
            outcome.Succeeded();
            outcome.UpdatedTo("facility.Companies", Notes.CompanyOf(branch), "Status", 2);
            outcome.Inserted("facility.CompanyCancellations", 1).Single().Value("LetterFileId").Should().NotBeNull();
        }));
    });

    [Scenario]
    public Task Branch_cannot_do_company_side_or_digital_work() => Scenario("کاربر شعبه کار شرکت و تصمیم دیجیتال را انجام نمی‌دهد", async () =>
    {
        var branch = await Cast.SignedIn(PanelRole.BranchUser);

        await When("سعی می‌کند به شرکت آلفا پرسنل معرفی کند", branch.Does(IntroducePersonnel.ToCompany(1, PersonnelBuilder.APerson(RunTag, 7))));
        await Then("403 — معرفی پرسنل کار شرکت است", branch.Sees(outcome => outcome.WasForbidden()));
        await When("سعی می‌کند مرحلهٔ شعبهٔ دیجیتال را تأیید کند (Q9)", branch.Does(DecideOnLoans.Approve(ApprovalStage.Digital, 1)));
        await Then("403 — این تصمیم فقط با دیجیتال و ادمین است", branch.Sees(outcome => outcome.WasForbidden()));
        await When("سعی می‌کند دلیل تازه در اطلاعات پایه بسازد", branch.Does(AddReason.OfType(2, "نباید ساخته شود")));
        await Then("403 — اطلاعات پایه فقط با ادمین", branch.Sees(outcome => outcome.WasForbidden()));
    });
}
