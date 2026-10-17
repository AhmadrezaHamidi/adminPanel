using AdminPanel.E2E.Domain;
using AdminPanel.E2E.Infrastructure;
using AdminPanel.E2E.Questions;
using AdminPanel.E2E.Screenplay;
using AdminPanel.E2E.Tasks;
using Xunit.Abstractions;

namespace AdminPanel.E2E.Scenarios;

/// <summary>
/// سناریوهای منفی تصمیم‌های بیزنس (Docs/AdminPanel-Matrix-Mapping.md، Docs/Story-Gap-Report.md بخش ۱):
/// Q12 — کاربر شعبه درخواست وامِ هنوز «در انتظار مدیر شرکت» را نمی‌بیند؛
/// Q16 — بازگردانی گزارش تغییرات فعلاً ساخته نمی‌شود.
/// </summary>
public sealed class BusinessDecisionNegativeScenarios(PanelEnvironment environment, ITestOutputHelper output) : ScenarioBase(environment, output)
{
    protected override string ActorTitle => "تصمیم‌های بیزنس (سناریوی منفی)";

    private static string LoansOf(int companyId) => $"LoanRequests?companyId={companyId}&pageSize=100";

    [Scenario]
    public Task Q12_branch_does_not_see_a_loan_still_waiting_for_the_company_manager() => Scenario("Q12 — درخواست «در انتظار مدیر» برای کاربر شعبه دیده نمی‌شود؛ بعد از تأیید مدیر دیده می‌شود", async () =>
    {
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);
        var manager = await Cast.SignedIn(PanelRole.CompanyManager);
        var branch = await Cast.SignedIn(PanelRole.BranchUser);
        var otherBranch = await Cast.SignedIn(PanelRole.OtherBranchUser);
        var admin = await Cast.SignedIn(PanelRole.Admin);

        await Given("یک نفر معرفی و تأیید شده و مدیر برایش وام خواسته است",
            hr.Does(LoadCompany.FromLookup()),
            hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 11))),
            hr.Sees(o => o.Succeeded()),
            manager.Does("تأیید پرسنل", a => DecideOnPersonnel.Approve(Notes.PersonnelOf(hr).ToArray()).PerformAs(a)),
            manager.Sees(o => o.Succeeded()),
            manager.Does(LoadCompany.FromLookup()),
            manager.Does("ثبت وام", a => RequestLoan.For(10_000_000, Notes.PersonnelOf(hr).ToArray()).PerformAs(a)),
            manager.Sees(o => o.Succeeded()));
        var request = Notes.LoansOf(manager).Single();
        var company = Notes.CompanyOf(manager);

        await Then("درخواست «در انتظار مدیر» است", manager.Sees(async a =>
            (await a.AsksFor(TheLoanStatus.Of(request))).Should().Be(LoanStatus.PendingManager)));
        await And("مدیر شرکت و ادمین آن را در فهرست می‌بینند", manager.Sees(async a =>
        {
            (await a.AsksFor(TheVisibleIds.In(LoansOf(company)))).Should().Contain(request);
            (await admin.AsksFor(TheVisibleIds.In(LoansOf(company)))).Should().Contain(request);
        }));
        await And("کاربر شعبه آن را در فهرست نمی‌بیند (هر دو شعبه)", branch.Sees(async a =>
        {
            (await a.AsksFor(TheVisibleIds.In(LoansOf(company)))).Should().NotContain(request, "Q12: مرحلهٔ مدیر شرکت هنوز به شعبه نرسیده");
            (await a.AsksFor(TheVisibleIds.In("LoanRequests?pageSize=100"))).Should().NotContain(request);
            (await otherBranch.AsksFor(TheVisibleIds.In("LoanRequests?pageSize=100"))).Should().NotContain(request);
        }));
        await And("جزئیات درخواست هم برای کاربر شعبه باز نمی‌شود", branch.Sees(async a =>
            (await a.AsksFor(TheStatusCode.Of($"/api/facility/LoanRequests/{request}"))).Should().BeOneOf([403, 404])));

        await When("مدیر درخواست را در صف خودش تأیید می‌کند", manager.Does(DecideOnLoans.Approve(ApprovalStage.Manager, request)));
        await Then("درخواست «در انتظار اعتبارات» می‌شود", manager.Sees(outcome =>
            outcome.Succeeded().UpdatedTo("facility.LoanRequests", request, "Status", (int)LoanStatus.PendingCredit)));
        await And("حالا کاربر شعبه آن را در فهرست و جزئیات می‌بیند", branch.Sees(async a =>
        {
            (await a.AsksFor(TheVisibleIds.In(LoansOf(company)))).Should().Contain(request);
            (await a.AsksFor(TheStatusCode.Of($"/api/facility/LoanRequests/{request}"))).Should().Be(200);
        }));
    });

    [Scenario]
    public Task Q12_branch_does_not_see_a_loan_the_company_manager_rejected() => Scenario("Q12 — درخواستِ ردشده توسط مدیر شرکت هم برای کاربر شعبه دیده نمی‌شود", async () =>
    {
        var hr = await Cast.SignedIn(PanelRole.CompanyHr);
        var manager = await Cast.SignedIn(PanelRole.CompanyManager);
        var branch = await Cast.SignedIn(PanelRole.BranchUser);

        await Given("یک نفر معرفی و تأیید شده و مدیر برایش وام خواسته است",
            hr.Does(LoadCompany.FromLookup()),
            hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag, 12))),
            hr.Sees(o => o.Succeeded()),
            manager.Does("تأیید پرسنل", a => DecideOnPersonnel.Approve(Notes.PersonnelOf(hr).ToArray()).PerformAs(a)),
            manager.Sees(o => o.Succeeded()),
            manager.Does(LoadCompany.FromLookup()),
            manager.Does("ثبت وام", a => RequestLoan.For(10_000_000, Notes.PersonnelOf(hr).ToArray()).PerformAs(a)),
            manager.Sees(o => o.Succeeded()));
        var request = Notes.LoansOf(manager).Single();
        var company = Notes.CompanyOf(manager);

        await When("مدیر درخواست را با دلیل رد می‌کند", manager.Does(DecideOnLoans.Reject(ApprovalStage.Manager, request)));
        await Then("وضعیت «ردشده توسط مدیر» (2) می‌شود", manager.Sees(outcome =>
            outcome.Succeeded().UpdatedTo("facility.LoanRequests", request, "Status", (int)LoanStatus.RejectedByManager)));
        await And("کاربر شعبه آن را نه در فهرست و نه در جزئیات می‌بیند", branch.Sees(async a =>
        {
            (await a.AsksFor(TheVisibleIds.In(LoansOf(company)))).Should().NotContain(request);
            (await a.AsksFor(TheStatusCode.Of($"/api/facility/LoanRequests/{request}"))).Should().BeOneOf([403, 404]);
        }));
        await And("مدیر شرکت همچنان آن را می‌بیند", manager.Sees(async a =>
            (await a.AsksFor(TheVisibleIds.In(LoansOf(company)))).Should().Contain(request)));
    });

    [Scenario]
    public Task Q16_restore_is_refused_for_everyone_and_the_button_is_off() => Scenario("Q16 — بازگردانی فعلاً ساخته نمی‌شود: ادمین هم رد می‌شود و هیچ ردیفی «قابل بازگردانی» نیست", async () =>
    {
        var admin = await Cast.SignedIn(PanelRole.Admin);
        var branch = await Cast.SignedIn(PanelRole.BranchUser);

        await Given("کاربر شعبه یک شرکت تازه ثبت و میانگین ماه را عوض کرده (تغییری که قبلاً قابل بازگردانی بود)",
            branch.Does(RegisterCompany.Using(CompanyBuilder.ACompany(RunTag + "q16").WithPlans(1))),
            branch.Sees(o => o.Succeeded()),
            branch.Does(SaveMonthlyAverage.Of(3_000_000_000)),
            branch.Sees(outcome =>
            {
                outcome.Succeeded();
                outcome.Wrote("facility.ChangeLogs");
            }));
        var company = Notes.CompanyOf(branch);
        var logId = long.Parse(Notes.LastOutcomeOf(branch).Changes.InsertedInto("facility.ChangeLogs").First().Key);

        await Then("ادمین ردیف را در گزارش می‌بیند ولی canRestore در هیچ ردیفی true نیست", admin.Sees(async a =>
        {
            var log = await Abilities.CallThePanelApi.As(a).Get($"/api/facility/ChangeLogs?companyId={company}&pageSize=100");
            log.ShouldSucceed("گزارش تغییرات");
            log.Items.Should().Contain(i => i["id"]!.GetValue<long>() == logId, "ردیف تغییر باید در گزارش باشد");
            log.Items.Should().OnlyContain(i => !i["canRestore"]!.GetValue<bool>(), "Q16: دکمهٔ بازگردانی نباید فعال شود");
        }));
        await When("ادمین همان تغییر را بازمی‌گرداند", admin.Does(RestoreChange.WithId(logId, "سناریوی منفی E2E Q16")));
        await Then("رد می‌شود (نه خطای سرور) و هیچ دادهٔ کسب‌وکاری عوض نمی‌شود", admin.Sees(outcome => outcome.WasRejected()));
        await When("کاربر شعبه هم همان بازگردانی را امتحان می‌کند", branch.Does(RestoreChange.WithId(logId, "سناریوی منفی E2E Q16")));
        await Then("403 — بازگردانی فقط ادمین (و فعلاً حتی ادمین هم نه)", branch.Sees(outcome => outcome.WasForbidden()));
    });
}
