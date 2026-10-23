using Microsoft.EntityFrameworkCore;
using FacilityService.Domain.Events.Loans;

namespace FacilityService.Tests.Handlers;

/// <summary>
/// رویدادهای دامین وام: Aggregate رویداد می‌دهد و گزارش تغییرات از روی رویداد (در همان تراکنش) ساخته می‌شود.
/// متن، دسته و JSON باید همان خروجی قبل از رویداد باشد.
/// </summary>
public class LoanDomainEventTests
{
    private static Registrar By => new(1, "tester", "T1", "شعبه", "100");

    [Fact]
    public void Aggregate_collects_events_in_order_and_drain_empties_it()
    {
        var batch = new LoanBatch(1, "100", 1, AllocationMode.Single, new DateOnly(2026, 10, 12), null, By, new DateTime(2026, 10, 12));
        batch.Add(10, 50_000_000, 1, By, new DateTime(2026, 10, 12));
        batch.Add(11, 40_000_000, 2, By, new DateTime(2026, 10, 12));
        batch.Submit(By, new DateTime(2026, 10, 12));
        batch.AddMember(12, 10_000_000, 3, By, new DateTime(2026, 10, 12));

        var events = batch.DrainEvents();
        Assert.Collection(events,
            e => Assert.Equal((2, 90_000_000), (((LoanBatchSubmitted)e).Count, ((LoanBatchSubmitted)e).Total)),
            e => Assert.Equal(12, ((LoanBatchMemberAdded)e).PersonnelId));
        Assert.True(events[0].Sequence < events[1].Sequence);
        Assert.Empty(batch.DrainEvents());
    }

    [Fact]
    public async Task Decision_writes_one_change_log_from_the_event_in_the_same_save()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var ali = (await host.As("manager", new GetApprovalQueueQuery { Stage = ApprovalStage.Manager })).Ok().Items.Single();
        var before = await host.Db(db => db.ChangeLogs.CountAsync());

        (await host.As("manager", new DecideLoanRequestsCommand { Stage = ApprovalStage.Manager, RequestIds = [ali.Id], Decision = DecisionType.Approve })).Ok();

        Assert.Equal(before + 1, await host.Db(db => db.ChangeLogs.CountAsync()));
        var log = await host.Db(db => db.ChangeLogs.OrderByDescending(l => l.Id).FirstAsync());
        Assert.Equal(ChangeLogCategory.Loan, log.Category);
        Assert.Equal("تأیید درخواست", log.Action);
        Assert.Equal($"مدیر شرکت: درخواست {PersianText.Number(ali.Id)}", log.Details);
        Assert.Equal("{\"status\":1}", log.Before);
        Assert.Equal("{\"status\":3}", log.After);
        Assert.Equal(host.Alfa, log.CompanyId);
    }

    [Fact]
    public async Task Skipped_request_writes_no_change_log()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var ali = (await host.As("manager", new GetApprovalQueueQuery { Stage = ApprovalStage.Manager })).Ok().Items.Single();
        (await host.As("manager", new DecideLoanRequestsCommand { Stage = ApprovalStage.Manager, RequestIds = [ali.Id], Decision = DecisionType.Approve })).Ok();
        var before = await host.Db(db => db.ChangeLogs.CountAsync());

        var again = (await host.As("manager", new DecideLoanRequestsCommand { Stage = ApprovalStage.Manager, RequestIds = [ali.Id], Decision = DecisionType.Approve })).Ok();

        Assert.Equal(0, again.Processed);
        Assert.Equal(before, await host.Db(db => db.ChangeLogs.CountAsync()));
    }

    [Fact]
    public async Task Cancel_writes_change_log_with_reason_and_status_change()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var reasonId = await host.ReasonIdAsync(ReasonType.LoanCancel);
        var reason = await host.Db(db => db.Reasons.Where(r => r.Id == reasonId).Select(r => r.Title).FirstAsync());
        var ali = (await host.As("manager", new GetApprovalQueueQuery { Stage = ApprovalStage.Manager })).Ok().Items.Single();

        (await host.As("manager", new CancelLoanRequestCommand { Id = ali.Id, ReasonId = reasonId, Description = "انصراف داد" })).Ok();

        var log = await host.Db(db => db.ChangeLogs.OrderByDescending(l => l.Id).FirstAsync());
        Assert.Equal("لغو درخواست وام", log.Action);
        Assert.Equal($"درخواست {PersianText.Number(ali.Id)}: {reason}", log.Details);
        Assert.Equal("{\"status\":1}", log.Before);
        Assert.Equal("{\"status\":8}", log.After);
    }

    [Fact]
    public async Task Create_batch_writes_one_summary_log_not_one_per_person()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var plan = await host.PlanIdAsync(ContractType.QardHasan, 4, 12);
        var before = await host.Db(db => db.ChangeLogs.CountAsync());

        (await host.As("hr.alfa", new CreateLoanRequestsCommand
        {
            CompanyId = host.Alfa, PlanId = plan, BaseDate = FacilityTestHost.Today, Mode = AllocationMode.Variable,
            Items = [new() { PersonnelId = host.People["رضا کریمی"], Amount = 30_000_000 }, new() { PersonnelId = host.People["مریم حسینی"], Amount = 20_000_000 }],
        })).Ok();

        Assert.Equal(before + 1, await host.Db(db => db.ChangeLogs.CountAsync()));
        var log = await host.Db(db => db.ChangeLogs.OrderByDescending(l => l.Id).FirstAsync());
        Assert.Equal("ثبت درخواست وام", log.Action);
        Assert.Contains($"{PersianText.Number(2)} نفر", log.Details);
        Assert.Contains(PersianText.Rial(50_000_000), log.Details);
        Assert.Equal($"{{\"plan\":{plan},\"total\":50000000,\"people\":2}}", log.After);
    }
}
