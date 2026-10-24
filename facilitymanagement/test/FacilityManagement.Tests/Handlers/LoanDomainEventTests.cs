using FacilityManagement.Contracts.Transaction;
using FacilityManagement.Domain.Events.Loans;
using FacilityManagement.Domain.Services.BasicInfo;
using FacilityManagement.Domain.Services.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityManagement.Tests.Handlers;

/// <summary>
/// رویدادهای دامین وام: Rules رویداد می‌دهد و گزارش تغییرات از روی رویداد (در همان UnitOfWork.SaveChanges) ساخته می‌شود.
/// متن، دسته و JSON باید همان خروجی قبل از رویداد باشد. این تست‌ها عمداً به کوئری لیست درخواست‌ها (LoanItemsAsync) وابسته نیستند.
/// </summary>
public class LoanDomainEventTests
{
    private static readonly Registrar By = new Registrar(1, "tester", "T1", "شعبه", "100");
    private static readonly DateTime At = new DateTime(2026, 10, 12, 6, 0, 0, DateTimeKind.Utc);

    private static Task<int> CountLogsAsync(FacilityTestHost host) => host.Db(db => db.ChangeLogs.CountAsync());

    private static Task<ChangeLogEntity> LastLogAsync(FacilityTestHost host) => host.Db(db => db.ChangeLogs.OrderByDescending(l => l.Id).FirstAsync());

    private static Task<long> PendingManagerLoanAsync(FacilityTestHost host) =>
        host.Db(db => db.LoanRequests.Where(l => l.CompanyId == host.Alfa && l.Status == LoanRequestStatus.PendingManager)
            .OrderBy(l => l.Id).Select(l => l.Id).FirstAsync());

    [Fact]
    public void Rules_collect_events_in_order_and_drain_empties_the_entity()
    {
        var batch = LoanBatchRules.Create(1, "100", 1, AllocationMode.Single, new DateOnly(2026, 10, 12), null, By, At);
        batch.AddRequest(10, 50_000_000, 1, By, At);
        batch.AddRequest(11, 40_000_000, 2, By, At);
        batch.Submit(By, At);
        batch.AddMember(12, 10_000_000, 3, By, At);

        var events = batch.DrainEvents();

        Assert.Equal(2, events.Count);
        var submitted = Assert.IsType<LoanBatchSubmitted>(events[0]);
        Assert.Equal((2, 90_000_000L), (submitted.Count, submitted.Total));
        Assert.Equal(12, Assert.IsType<LoanBatchMemberAdded>(events[1]).PersonnelId);
        Assert.True(events[0].Sequence < events[1].Sequence);
        Assert.Empty(batch.DrainEvents());
    }

    [Fact]
    public async Task Decision_command_writes_one_change_log_from_the_event_in_the_same_save()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var id = await PendingManagerLoanAsync(host);
        var before = await CountLogsAsync(host);

        var result = (await host.As("manager", new DecideLoanRequestsCommand
        {
            Stage = ApprovalStage.Manager, RequestIds = new List<long> { id }, Decision = DecisionType.Approve,
        })).Ok();

        Assert.Equal(1, result.Processed);
        Assert.Equal(before + 1, await CountLogsAsync(host));
        var log = await LastLogAsync(host);
        Assert.Equal(ChangeLogCategory.Loan, log.Category);
        Assert.Equal("تأیید درخواست", log.Action);
        Assert.Equal($"مدیر شرکت: درخواست {PersianText.Number(id)}", log.Details);
        Assert.Equal("{\"status\":1}", log.Before);
        Assert.Equal("{\"status\":3}", log.After);
        Assert.Equal(host.Alfa, log.CompanyId);
    }

    [Fact]
    public async Task Skipped_request_in_a_group_decision_writes_no_change_log()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var id = await PendingManagerLoanAsync(host);
        var approve = new DecideLoanRequestsCommand
        {
            Stage = ApprovalStage.Manager, RequestIds = new List<long> { id }, Decision = DecisionType.Approve,
        };
        (await host.As("manager", approve)).Ok();
        var before = await CountLogsAsync(host);

        var again = (await host.As("manager", approve)).Ok();

        Assert.Equal(0, again.Processed);
        Assert.Equal(before, await CountLogsAsync(host));
    }

    [Fact]
    public async Task Automatic_manager_approval_at_registration_does_not_log_a_stage_decision()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var id = await PendingManagerLoanAsync(host);
        var before = await CountLogsAsync(host);

        await host.Scoped(async sp =>
        {
            var loan = await sp.GetRequiredService<ILoanRepository>().Requests.Include(l => l.History).FirstAsync(l => l.Id == id);
            Assert.True(loan.TryDecide(ApprovalStage.Manager, true, null, "ثبت توسط تأییدکنندهٔ مرحلهٔ مدیر شرکت", By, At, raiseEvent: false));
            await sp.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
            return 0;
        });

        Assert.Equal(before, await CountLogsAsync(host));
    }

    [Fact]
    public async Task Cancel_writes_change_log_with_reason_and_status_change()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var id = await PendingManagerLoanAsync(host);
        var before = await CountLogsAsync(host);
        string reasonTitle = null!;

        await host.Scoped(async sp =>
        {
            var reason = await sp.GetRequiredService<ISchemeRepository>().Reasons.FirstAsync(r => r.Type == ReasonType.LoanCancel && r.IsActive);
            reasonTitle = reason.Title;
            var loan = await sp.GetRequiredService<ILoanRepository>().Requests.Include(l => l.History).FirstAsync(l => l.Id == id);
            loan.Cancel(reason, "انصراف داد", By, At);
            await sp.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
            return 0;
        });

        Assert.Equal(before + 1, await CountLogsAsync(host));
        var log = await LastLogAsync(host);
        Assert.Equal("لغو درخواست وام", log.Action);
        Assert.Equal($"درخواست {PersianText.Number(id)}: {reasonTitle}", log.Details);
        Assert.Equal("{\"status\":1}", log.Before);
        Assert.Equal("{\"status\":8}", log.After);
    }
}
