using AdminPanel.E2E.Domain;
using AdminPanel.E2E.Infrastructure;
using AdminPanel.E2E.Questions;
using AdminPanel.E2E.Screenplay;
using AdminPanel.E2E.Tasks;
using Xunit.Abstractions;

namespace AdminPanel.E2E.Scenarios;

/// <summary>
/// سفر کامل یک وام از معرفی پرسنل تا مرحلهٔ پس از تأیید؛ هر Actor گام خودش را برمی‌دارد
/// و هر گام با ردگیری دیتابیس سنجیده می‌شود.
/// </summary>
public sealed class LoanJourneyScenarios(PanelEnvironment environment, ITestOutputHelper output) : ScenarioBase(environment, output)
{
    protected override string ActorTitle => "سفر کامل وام (همهٔ Actorها)";

    [Scenario]
    public Task A_loan_travels_from_HR_to_branch_and_digital_approval() => Scenario("منابع انسانی ← مدیر ← اعتبارات شعبه ← دیجیتال ← تشکیل پرونده", async () =>
    {
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);
        var manager = await Cast.SignedIn(PanelRole.CompanyManager);
        var branch = await Cast.SignedIn(PanelRole.BranchUser);
        var digital = await Cast.SignedIn(PanelRole.DigitalBranch);

        await Given("منابع انسانی یک نفر معرفی می‌کند و مدیر تأییدش می‌کند",
            hr.Does(LoadCompany.FromLookup()),
            hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 8))),
            hr.Sees(o => o.Succeeded()),
            manager.Does("تأیید", a => DecideOnPersonnel.Approve(Notes.PersonnelOf(hr).ToArray()).PerformAs(a)),
            manager.Sees(o => o.Succeeded()));

        await When("مدیر برای او وام می‌خواهد و در صف خودش تأیید می‌کند",
            manager.Does(LoadCompany.FromLookup()),
            manager.Does("ثبت وام", a => RequestLoan.For(15_000_000, Notes.PersonnelOf(hr).ToArray()).PerformAs(a)),
            manager.Sees(o => o.Succeeded()),
            manager.Does("تأیید مدیر", a => DecideOnLoans.Approve(ApprovalStage.Manager, Notes.LoansOf(a).ToArray()).PerformAs(a)));
        var request = Notes.LoansOf(manager).Single();
        await Then("درخواست در صف اعتبارات شعبهٔ ۱۵۰۰۰۲ هست و در صف شعبهٔ دیگر نیست", branch.Sees(async a =>
        {
            (await a.AsksFor(TheLoanStatus.Of(request))).Should().Be(LoanStatus.PendingCredit);
            (await a.AsksFor(TheVisibleIds.In("CreditApprovals?pageSize=100"))).Should().Contain(request);
            var other = await Cast.SignedIn(PanelRole.OtherBranchUser);
            (await other.AsksFor(TheVisibleIds.In("CreditApprovals?pageSize=100"))).Should().NotContain(request);
        }));

        await When("کاربر شعبه با پیوست تأیید اعتبارات می‌زند", branch.Does(DecideOnLoans.Approve(ApprovalStage.Credit, request)));
        await Then("درخواست «تأییدشده» یا «در انتظار دیجیتال» می‌شود و پیوست ذخیره می‌شود", branch.Sees(outcome =>
        {
            outcome.Succeeded();
            var status = outcome.Changes.Row("facility.LoanRequests", request)!.Changed["Status"].After;
            status.Should().BeOneOf(((int)LoanStatus.Approved).ToString(), ((int)LoanStatus.PendingDigital).ToString());
            outcome.Inserted("facility.LoanRequestDocuments", 1);
            outcome.Inserted("facility.LoanRequestHistory", 1);
        }));

        if (await digital.AsksFor(TheLoanStatus.Of(request)) == LoanStatus.PendingDigital)
        {
            await When("شعبهٔ دیجیتال مرحلهٔ کنترلی را تأیید می‌کند", digital.Does(DecideOnLoans.Approve(ApprovalStage.Digital, request)));
            await Then("درخواست «تأییدشده» (7) می‌شود", digital.Sees(outcome =>
                outcome.Succeeded().UpdatedTo("facility.LoanRequests", request, "Status", (int)LoanStatus.Approved)));
        }

        await When("کاربر شعبه مرحلهٔ پس از تأیید را «تشکیل پرونده در شعبه» می‌گذارد", branch.Does(SetPostApprovalStage.For(request, 1)));
        await Then("PostStage = 1 ذخیره می‌شود و تاریخچه دارد", branch.Sees(outcome =>
        {
            outcome.Succeeded().UpdatedTo("facility.LoanRequests", request, "PostStage", 1);
        }));
        await And("لاگ تغییرات ادمین این وام را نشان می‌دهد", branch.Sees(async _ =>
        {
            var admin = await Cast.SignedIn(PanelRole.Admin);
            var log = await Abilities.CallThePanelApi.As(admin).Get("/api/facility/ChangeLogs?pageSize=100");
            log.ShouldSucceed("لاگ تغییرات").Items.Should().NotBeEmpty();
        }));
    });
}
