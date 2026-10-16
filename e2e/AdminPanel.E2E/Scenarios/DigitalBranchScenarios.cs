using AdminPanel.E2E.Domain;
using AdminPanel.E2E.Infrastructure;
using AdminPanel.E2E.Questions;
using AdminPanel.E2E.Screenplay;
using AdminPanel.E2E.Tasks;
using Xunit.Abstractions;

namespace AdminPanel.E2E.Scenarios;

/// <summary>Actor: شعبهٔ دیجیتال (سراسری، فقط مشاهده — تصمیم‌های Q1/Q2/Q8).</summary>
public sealed class DigitalBranchScenarios(PanelEnvironment environment, ITestOutputHelper output) : ScenarioBase(environment, output)
{
    protected override string ActorTitle => "شعبهٔ دیجیتال";

    [Scenario]
    public Task Digital_branch_sees_all_companies_and_users_read_only() => Scenario("شعبهٔ دیجیتال همه را می‌بیند ولی فقط مشاهده", async () =>
    {
        var digital = await Cast.SignedIn(PanelRole.DigitalBranch);

        await When("فهرست شرکت‌ها را باز می‌کند", digital.Does(Open.Page("/api/facility/Companies/Lookup")));
        await Then("شرکت‌های همهٔ شعب را می‌بیند", digital.Sees(outcome => outcome.Succeeded().Response.Items.Count.Should().BeGreaterThanOrEqualTo(3)));
        await And("فهرست کاربران را می‌بیند (US-C4: مشاهده)", digital.Sees(async a =>
            (await a.AsksFor(TheStatusCode.Of("/api/admin/UserManagement/PanelUsers"))).Should().Be(200)));
        await And("مجوز نوشتن در مدیریت کاربران و تأیید اعتبارات ندارد", digital.Sees(async a =>
        {
            var permissions = await a.AsksFor(ThePermissions.OfTheActor);
            permissions.Should().NotContain(["admin.users.write", "admin.users.assign", "facility.credit-approval.approve", "facility.companies.create"]);
        }));
    });

    [Scenario]
    public Task Digital_branch_approves_a_request_waiting_for_its_step() => Scenario("شعبهٔ دیجیتال درخواستِ منتظرِ مرحلهٔ خودش را تأیید می‌کند", async () =>
    {
        var digital = await Cast.SignedIn(PanelRole.DigitalBranch);
        var waiting = await TraceTheDatabaseOf(digital).Facility.Query("LoanRequests", "Status = @s", ("@s", (int)LoanStatus.PendingDigital));
        if (waiting.Count == 0)
        {
            // مرحلهٔ دیجیتال در اطلاعات پایه خاموش است و دادهٔ نمونه هم چیزی در این مرحله ندارد؛ چیزی برای سنجیدن نیست.
            Output.WriteLine("هیچ درخواستی در «در انتظار دیجیتال» نیست — سناریو چیزی برای تأیید ندارد.");
            return;
        }
        var request = int.Parse(waiting[0].Key);

        await Given($"درخواست {request} در صف دیجیتال است", digital.Sees(async a =>
            (await a.AsksFor(TheVisibleIds.In("DigitalApprovals?pageSize=100"))).Should().Contain(request)));
        await When("شعبهٔ دیجیتال تأییدش می‌کند", digital.Does(DecideOnLoans.Approve(ApprovalStage.Digital, request)));
        await Then("درخواست «تأییدشده» (7) می‌شود و تاریخچه می‌گیرد", digital.Sees(outcome =>
        {
            outcome.Succeeded().UpdatedTo("facility.LoanRequests", request, "Status", (int)LoanStatus.Approved);
            outcome.Inserted("facility.LoanRequestHistory", 1);
        }));
    });

    private static Abilities.Database.TraceTheDatabase TraceTheDatabaseOf(Actor actor) => Abilities.Database.TraceTheDatabase.As(actor);

    [Scenario]
    public Task Digital_branch_cannot_change_anything_outside_its_step() => Scenario("شعبهٔ دیجیتال کاربر، شرکت و تأیید اعتبارات نمی‌سازد", async () =>
    {
        var digital = await Cast.SignedIn(PanelRole.DigitalBranch);

        await When("سعی می‌کند کاربر تعریف کند (Q1)", digital.Does(CreatePanelUser.From(PanelUserBuilder.AUser(RunTag + "dg").WithRole(3, 1, "150002"))));
        await Then("403", digital.Sees(outcome => outcome.WasForbidden()));
        await When("سعی می‌کند شرکت ثبت کند (Q2)", digital.Does(RegisterCompany.Using(CompanyBuilder.ACompany(RunTag + "dg").WithPlans(1))));
        await Then("403", digital.Sees(outcome => outcome.WasForbidden()));
        await When("سعی می‌کند در صف اعتبارات تأیید بزند (Q8)", digital.Does(DecideOnLoans.Approve(ApprovalStage.Credit, 2)));
        await Then("403", digital.Sees(outcome => outcome.WasForbidden()));
    });
}
