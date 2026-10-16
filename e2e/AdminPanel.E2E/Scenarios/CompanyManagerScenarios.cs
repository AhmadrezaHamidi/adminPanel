using AdminPanel.E2E.Domain;
using AdminPanel.E2E.Infrastructure;
using AdminPanel.E2E.Questions;
using AdminPanel.E2E.Screenplay;
using AdminPanel.E2E.Tasks;
using Xunit.Abstractions;

namespace AdminPanel.E2E.Scenarios;

/// <summary>Actor: مدیر شرکت (manager — دامنهٔ شرکت آلفا).</summary>
public sealed class CompanyManagerScenarios(PanelEnvironment environment, ITestOutputHelper output) : ScenarioBase(environment, output)
{
    protected override string ActorTitle => "مدیر شرکت";

    [Scenario]
    public Task Manager_approves_one_and_rejects_another_introduced_employee() => Scenario("مدیر یکی از معرفی‌شده‌ها را تأیید و دیگری را رد می‌کند", async () =>
    {
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);
        var manager = await Cast.SignedIn(PanelRole.CompanyManager);

        await Given("منابع انسانی دو نفر را معرفی کرده",
            hr.Does(LoadCompany.FromLookup()),
            hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 2))),
            hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 3))),
            hr.Sees(_ => Notes.PersonnelOf(hr).Should().HaveCount(2, "هر دو معرفی باید موفق باشد")));
        var (accepted, refused) = (Notes.PersonnelOf(hr)[0], Notes.PersonnelOf(hr)[1]);

        await When("مدیر نفر اول را تأیید می‌کند", manager.Does(DecideOnPersonnel.Approve(accepted)));
        await Then("وضعیت او «تأییدشده» (2) و یک تاریخچه ثبت می‌شود", manager.Sees(outcome =>
        {
            outcome.Succeeded();
            outcome.UpdatedTo("facility.Personnel", accepted, "Status", 2);
            outcome.Inserted("facility.PersonnelHistory", 1);
        }));

        await When("مدیر نفر دوم را با دلیل رد می‌کند", manager.Does(DecideOnPersonnel.Reject("سناریوی E2E", refused)));
        await Then("وضعیت او «ردشده» (3) با دلیل ثبت می‌شود", manager.Sees(outcome =>
        {
            outcome.Succeeded();
            outcome.UpdatedTo("facility.Personnel", refused, "Status", 3);
            outcome.Changes.Row("facility.Personnel", refused)!.Value("RejectReason").Should().NotBeNullOrWhiteSpace();
        }));
    });

    [Scenario]
    public Task Manager_requests_a_loan_for_approved_employees_and_sends_it_to_credit() => Scenario("مدیر برای پرسنل تأییدشده وام ثبت می‌کند و به اعتبارات می‌فرستد", async () =>
    {
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);
        var manager = await Cast.SignedIn(PanelRole.CompanyManager);

        await Given("دو نفر معرفی و تأیید شده‌اند",
            hr.Does(LoadCompany.FromLookup()),
            hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 4))),
            hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 5))),
            hr.Sees(_ => Notes.PersonnelOf(hr).Should().HaveCount(2, "هر دو معرفی باید موفق باشد")),
            manager.Does("تأیید هر دو", a => DecideOnPersonnel.Approve(Notes.PersonnelOf(hr).ToArray()).PerformAs(a)),
            manager.Sees(o => o.Succeeded()));
        var people = Notes.PersonnelOf(hr).ToArray();

        await When("مدیر شرکت آلفا را انتخاب می‌کند و برای هر دو ۱۰ میلیون وام می‌خواهد",
            manager.Does(LoadCompany.FromLookup()), manager.Does(RequestLoan.For(10_000_000, people)));
        await Then("یک دسته و دو درخواست «در انتظار مدیر» با همان مبلغ ثبت می‌شود", manager.Sees(outcome =>
        {
            outcome.Succeeded();
            outcome.Inserted("facility.LoanBatches", 1);
            var requests = outcome.Inserted("facility.LoanRequests", 2);
            requests.Should().OnlyContain(r => r.Value("Status") == "1" && r.Value("Amount") == "10000000");
            requests.Select(r => int.Parse(r.Value("PersonnelId")!)).Should().BeEquivalentTo(people);
        }));

        await When("مدیر هر دو درخواست را در صف خودش تأیید می‌کند",
            manager.Does("تأیید هر دو", a => DecideOnLoans.Approve(ApprovalStage.Manager, Notes.LoansOf(a).ToArray()).PerformAs(a)));
        await Then("هر دو به «در انتظار اعتبارات» (3) می‌روند و تاریخچه می‌گیرند", manager.Sees(outcome =>
        {
            outcome.Succeeded();
            foreach (var id in Notes.LoansOf(manager))
                outcome.UpdatedTo("facility.LoanRequests", id, "Status", (int)LoanStatus.PendingCredit);
            outcome.Inserted("facility.LoanRequestHistory", 2);
        }));
    });

    [Scenario]
    public Task Manager_cancels_a_request_before_credit_approval() => Scenario("مدیر درخواست یک نفر را قبل از تأیید اعتبارات لغو می‌کند", async () =>
    {
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);
        var manager = await Cast.SignedIn(PanelRole.CompanyManager);

        await Given("یک نفر تأییدشده و درخواست وامش ثبت شده",
            hr.Does(LoadCompany.FromLookup()),
            hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 6))),
            hr.Sees(o => o.Succeeded()),
            manager.Does("تأیید", a => DecideOnPersonnel.Approve(Notes.PersonnelOf(hr).ToArray()).PerformAs(a)),
            manager.Sees(o => o.Succeeded()),
            manager.Does(LoadCompany.FromLookup()),
            manager.Does("ثبت وام", a => RequestLoan.For(12_000_000, Notes.PersonnelOf(hr).ToArray()).PerformAs(a)),
            manager.Sees(outcome => outcome.Succeeded()));
        var request = Notes.LoansOf(manager).Single();

        await When("مدیر همان درخواست را با دلیل لغو می‌کند", manager.Does(CancelLoanRequest.WithId(request)));
        await Then("وضعیت «لغوشده» (8) می‌شود", manager.Sees(outcome =>
        {
            outcome.Succeeded();
            outcome.UpdatedTo("facility.LoanRequests", request, "Status", (int)LoanStatus.Cancelled);
        }));
    });

    [Scenario]
    public Task Manager_of_another_company_cannot_see_alfa() => Scenario("مدیر شرکت دیگر شرکت آلفا و صفش را نمی‌بیند", async () =>
    {
        var gamma = await Cast.SignedIn(PanelRole.OtherCompanyManager);

        await When("مدیر گاما فهرست شرکت‌ها را باز می‌کند", gamma.Does(Open.Page("/api/facility/Companies/Lookup")));
        await Then("آلفا در فهرست نیست", gamma.Sees(outcome =>
            outcome.Succeeded().Response.Items.Select(i => i["title"]!.ToString()).Should().NotContain(t => t.Contains("آلفا"))));
        await And("پرسنل آلفا را نمی‌بیند", gamma.Sees(async a =>
            (await a.AsksFor(TheStatusCode.Of("/api/facility/Companies/1/Personnel"))).Should().BeOneOf([403, 404])));
    });
}
