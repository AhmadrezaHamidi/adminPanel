using AdminPanel.E2E.Domain;
using AdminPanel.E2E.Infrastructure;
using AdminPanel.E2E.Questions;
using AdminPanel.E2E.Screenplay;
using AdminPanel.E2E.Tasks;
using Xunit.Abstractions;

namespace AdminPanel.E2E.Scenarios;

/// <summary>Actor: منابع انسانی شرکت (hr.alfa — دامنهٔ شرکت آلفا).</summary>
public sealed class CompanyHrScenarios(PanelEnvironment environment, ITestOutputHelper output) : ScenarioBase(environment, output)
{
    protected override string ActorTitle => "منابع انسانی شرکت";

    [Scenario]
    public Task HR_loads_its_company_and_introduces_a_new_employee() => Scenario("منابع انسانی شرکت را انتخاب می‌کند و پرسنل تازه معرفی می‌کند", async () =>
    {
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);
        var person = PersonnelBuilder.APerson(RunTag);

        await Given("منابع انسانی شرکت آلفا را از دراپ‌داون انتخاب کرده", hr.Does(LoadCompany.FromLookup()));
        await When("یک نفر با کد ملی معتبر معرفی می‌کند", hr.Does(IntroducePersonnel.ToTheLoadedCompany(person)));
        await Then("یک ردیف پرسنل «در انتظار مدیر» برای همان شرکت و یک ردیف تاریخچه ثبت می‌شود", hr.Sees(outcome =>
        {
            outcome.Succeeded();
            var row = outcome.Inserted("facility.Personnel", 1).Single();
            row.Value("NationalCode").Should().Be(person.NationalCode);
            row.Value("FullName").Should().Be(person.FullName);
            row.Value("Status").Should().Be("1", "تازه‌معرفی‌شده باید در انتظار تأیید مدیر باشد");
            row.Value("CompanyId").Should().Be(Notes.CompanyOf(hr).ToString());
            outcome.Inserted("facility.PersonnelHistory", 1);
        }));
        await And("فرد در فهرست پرسنل شرکت دیده می‌شود", hr.Sees(async a =>
        {
            var visible = await a.AsksFor(TheVisibleIds.In($"Companies/{Notes.CompanyOf(a)}/Personnel?pageSize=100"));
            visible.Should().Contain(Notes.PersonnelOf(a).Single());
        }));
    });

    [Scenario]
    public Task HR_sees_only_its_own_company() => Scenario("منابع انسانی فقط شرکت خودش را می‌بیند", async () =>
    {
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);

        await When("فهرست شرکت‌ها را باز می‌کند", hr.Does(Open.Page("/api/facility/Companies/Lookup")));
        await Then("فقط شرکت آلفا در فهرست است", hr.Sees(outcome =>
        {
            outcome.Succeeded();
            outcome.Response.Items.Select(i => i["title"]!.ToString()).Should().ContainSingle().Which.Should().Contain("آلفا");
        }));
        await And("پرسنل شرکت گاما (شرکت دیگر) را نمی‌بیند", hr.Sees(async a =>
            (await a.AsksFor(TheStatusCode.Of("/api/facility/Companies/3/Personnel"))).Should().BeOneOf([403, 404], "خارج از دامنهٔ شرکت")));
    });

    [Scenario]
    public Task HR_cannot_introduce_someone_with_an_invalid_national_code() => Scenario("کد ملی نامعتبر پذیرفته نمی‌شود و چیزی ذخیره نمی‌شود", async () =>
    {
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);

        await Given("شرکت آلفا انتخاب شده", hr.Does(LoadCompany.FromLookup()));
        await When("فردی با کد ملی با رقم کنترل غلط معرفی می‌کند",
            hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 9).WithNationalCode(NationalCode.Invalid()))));
        await Then("درخواست با خطای اعتبارسنجی رد می‌شود و دیتابیس دست نمی‌خورد", hr.Sees(outcome => outcome.WasRejected()));
    });

    [Scenario]
    public Task HR_cannot_approve_personnel() => Scenario("منابع انسانی نمی‌تواند پرسنل را تأیید کند (کار مدیر شرکت است)", async () =>
    {
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);

        await Given("یک نفر معرفی کرده", hr.Does(LoadCompany.FromLookup()), hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 1))), hr.Sees(o => o.Succeeded()));
        await When("سعی می‌کند همان فرد را تأیید کند", hr.Does("تأیید", a => DecideOnPersonnel.Approve(Notes.PersonnelOf(a).ToArray()).PerformAs(a)));
        await Then("پاسخ 403 است و وضعیت فرد عوض نمی‌شود", hr.Sees(outcome => outcome.WasForbidden()));
    });
}
