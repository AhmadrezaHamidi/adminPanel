using Microsoft.EntityFrameworkCore;

namespace FacilityService.Tests.Handlers;

/// <summary>
/// هدر Idempotency-Key روی ثبت درخواست وام (US-D3): تکرار همان کلید همان نتیجه را می‌دهد و ثبت دوم نمی‌سازد،
/// کلید با محتوای دیگر 409 است، کلید به کاربر و شرکت محدود است، و بدون کلید رفتار قبلی حفظ می‌شود.
/// </summary>
public class LoanIdempotencyTests
{
    private static async Task<CreateLoanRequestsCommand> NewCommandAsync(FacilityTestHost host, params string[] people)
    {
        var plan = await host.PlanIdAsync(ContractType.QardHasan, 4, 12);
        return new CreateLoanRequestsCommand
        {
            CompanyId = host.Alfa, PlanId = plan, BaseDate = FacilityTestHost.Today, Mode = AllocationMode.Variable,
            Items = people.Select(p => new LoanRequestItemInput { PersonnelId = host.People[p], Amount = 30_000_000 }).ToList(),
            IdempotencyKey = "key-1",
        };
    }

    private static Task<(int Batches, int Requests, int Logs)> CountsAsync(FacilityTestHost host) =>
        host.Db(async db => (
            await db.LoanBatches.CountAsync(),
            await db.LoanRequests.CountAsync(),
            await db.ChangeLogs.CountAsync(l => l.Action == "ثبت درخواست وام")));

    [Fact]
    public async Task Same_key_and_same_payload_returns_the_first_result_and_creates_nothing_new()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var cmd = await NewCommandAsync(host, "رضا کریمی", "مریم حسینی");
        var before = await CountsAsync(host);

        var first = await host.As("hr.alfa", cmd);
        var firstBatch = first.Ok();
        Assert.DoesNotContain("قبلاً ثبت شده", first.Message);
        var afterFirst = await CountsAsync(host);
        Assert.Equal((before.Batches + 1, before.Requests + 2, before.Logs + 1), afterFirst);

        // بدون کلید، همین ثبت دوم به‌خاطر «درخواست باز» رد می‌شد؛ با کلید همان نتیجه برمی‌گردد
        var second = await host.As("hr.alfa", cmd);
        var secondBatch = second.Ok();
        Assert.Contains("قبلاً ثبت شده", second.Message);
        Assert.Equal(firstBatch.BatchId, secondBatch.BatchId);
        Assert.Equal(firstBatch.Total, secondBatch.Total);
        Assert.Equal(firstBatch.Requests.Select(r => r.Id), secondBatch.Requests.Select(r => r.Id));
        Assert.Equal(afterFirst, await CountsAsync(host));

        // هر چند بار دیگر هم همان
        Assert.Equal(firstBatch.BatchId, (await host.As("hr.alfa", cmd)).Ok().BatchId);
        Assert.Equal(afterFirst, await CountsAsync(host));
    }

    [Fact]
    public async Task Replay_after_the_first_request_moved_on_still_returns_the_batch()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var cmd = await NewCommandAsync(host, "رضا کریمی");
        var first = (await host.As("hr.alfa", cmd)).Ok();

        // مدیر شرکت درخواست را تأیید می‌کند ← وضعیت جلو می‌رود؛ تکرار با همان کلید وضعیت فعلی همان ثبت را می‌دهد
        (await host.As("manager", new DecideLoanRequestsCommand
        {
            Stage = ApprovalStage.Manager, RequestIds = first.Requests.Select(r => r.Id).ToList(), Decision = DecisionType.Approve,
        })).Ok();

        var again = (await host.As("hr.alfa", cmd)).Ok();
        Assert.Equal(first.BatchId, again.BatchId);
        Assert.All(again.Requests, r => Assert.Equal(LoanRequestStatus.PendingCredit, r.Status));
    }

    [Fact]
    public async Task Same_key_with_a_different_payload_is_409_and_creates_nothing()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var cmd = await NewCommandAsync(host, "رضا کریمی");
        (await host.As("hr.alfa", cmd)).Ok();
        var counts = await CountsAsync(host);

        var otherAmount = cmd with { Items = [new() { PersonnelId = host.People["رضا کریمی"], Amount = 40_000_000 }] };
        (await host.As("hr.alfa", otherAmount)).Fails(409, "Idempotency-Key");
        var otherPerson = cmd with { Items = [new() { PersonnelId = host.People["مریم حسینی"], Amount = 30_000_000 }] };
        (await host.As("hr.alfa", otherPerson)).Fails(409, "Idempotency-Key");
        (await host.As("hr.alfa", cmd with { Description = "توضیح تازه" })).Fails(409);
        Assert.Equal(counts, await CountsAsync(host));
    }

    [Fact]
    public async Task Fields_that_do_not_apply_to_the_chosen_mode_do_not_make_a_different_request()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var plan = await host.PlanIdAsync(ContractType.QardHasan, 4, 12);
        var person = host.People["رضا کریمی"];
        var single = new CreateLoanRequestsCommand
        {
            CompanyId = host.Alfa, PlanId = plan, BaseDate = FacilityTestHost.Today, Mode = AllocationMode.Single, Amount = 30_000_000,
            Items = [new() { PersonnelId = person }], IdempotencyKey = "single-1",
        };
        var first = (await host.As("hr.alfa", single)).Ok();

        // در حالت «مبلغ یکسان» مبلغ هر نفر نادیده گرفته می‌شود ← همان درخواست است
        var again = (await host.As("hr.alfa", single with { Items = [new() { PersonnelId = person, Amount = 99_000_000 }] })).Ok();
        Assert.Equal(first.BatchId, again.BatchId);
        // توضیح خالی و فاصله یکی‌اند
        Assert.Equal(first.BatchId, (await host.As("hr.alfa", single with { Description = "  " })).Ok().BatchId);
    }

    [Fact]
    public async Task Without_a_key_behaviour_is_unchanged_and_blank_key_counts_as_no_key()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var cmd = (await NewCommandAsync(host, "رضا کریمی")) with { IdempotencyKey = null };
        (await host.As("hr.alfa", cmd)).Ok();
        (await host.As("hr.alfa", cmd)).Fails(400, "درخواست باز");
        (await host.As("hr.alfa", cmd with { IdempotencyKey = "   " })).Fails(400, "درخواست باز");

        Assert.Equal(0, await host.Db(db => db.LoanBatches.CountAsync(b => b.IdempotencyKey != null)));
    }

    [Theory]
    [InlineData("has space")]
    [InlineData("کلید")]
    [InlineData("a/b")]
    public async Task Malformed_key_is_400(string key)
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var cmd = (await NewCommandAsync(host, "رضا کریمی")) with { IdempotencyKey = key };
        (await host.As("hr.alfa", cmd)).Fails(400, "Idempotency-Key");
        Assert.Equal(0, await host.Db(db => db.LoanBatches.CountAsync(b => b.IdempotencyKey != null)));
    }

    [Fact]
    public async Task Key_longer_than_100_characters_is_400_and_exactly_100_is_accepted()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var cmd = await NewCommandAsync(host, "رضا کریمی");
        (await host.As("hr.alfa", cmd with { IdempotencyKey = new string('a', 101) })).Fails(400, "Idempotency-Key");
        (await host.As("hr.alfa", cmd with { IdempotencyKey = new string('a', 100) })).Ok();
    }

    [Fact]
    public async Task Key_is_scoped_to_the_user_so_another_user_never_gets_someone_elses_result()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var hr = (await host.As("hr.alfa", await NewCommandAsync(host, "رضا کریمی"))).Ok();

        // مدیر شرکت (همان شرکت، مجوز ثبت دارد) با همان متن کلید ولی پرسنل دیگر ← ثبت مستقل، نه 409 و نه نتیجهٔ دیگری
        var manager = (await host.As("manager", await NewCommandAsync(host, "مریم حسینی"))).Ok();
        Assert.NotEqual(hr.BatchId, manager.BatchId);
        Assert.Equal(2, await host.Db(db => db.LoanBatches.CountAsync(b => b.IdempotencyKey != null)));
    }

    [Fact]
    public async Task Out_of_scope_user_gets_404_even_with_a_known_key()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var cmd = await NewCommandAsync(host, "رضا کریمی");
        (await host.As("hr.alfa", cmd)).Ok();

        // قبل از هر Replay دامنه چک می‌شود؛ وجود ثبت برای کاربر شرکت دیگر لو نمی‌رود
        (await host.As("manager3", cmd)).Fails(404);
        (await host.As("branch2", cmd)).Fails(404);
    }

    [Fact]
    public async Task Failed_attempt_with_a_key_does_not_burn_the_key()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var cmd = await NewCommandAsync(host, "رضا کریمی");

        // اعتبارسنجی شکست می‌خورد ← چیزی ذخیره نمی‌شود؛ بعد از اصلاح همان کلید کار می‌کند
        (await host.As("hr.alfa", cmd with { BaseDate = FacilityTestHost.Today.AddDays(-40) })).Fails(400, "یک ماه");
        Assert.Equal(0, await host.Db(db => db.LoanBatches.CountAsync(b => b.IdempotencyKey != null)));
        (await host.As("hr.alfa", cmd)).Ok();
    }

    [Fact]
    public async Task Database_enforces_one_batch_per_company_and_key_but_allows_many_without_a_key()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var plan = await host.PlanIdAsync(ContractType.QardHasan, 4, 12);
        var by = new Registrar(6, "hr.alfa", "U6", "شعبه 150002", "150002");
        LoanBatch New(string key = null)
        {
            var b = new LoanBatch(host.Alfa, "150002", plan, AllocationMode.Single, FacilityTestHost.Today, null, by, host.Time.GetUtcNow().UtcDateTime);
            if (key != null) b.UseIdempotency(key, new string('A', 64));
            return b;
        }

        await host.Db(async db => { db.LoanBatches.AddRange(New(), New(), New("6:dup")); await db.SaveChangesAsync(); return 0; });
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            host.Db(async db => { db.LoanBatches.Add(New("6:dup")); await db.SaveChangesAsync(); return 0; }));
    }
}
