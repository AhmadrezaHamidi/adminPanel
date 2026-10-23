using Microsoft.EntityFrameworkCore;

namespace FacilityService.Tests.Handlers;

/// <summary>
/// گزارش تغییرات شرکت‌ها، پرسنل و اطلاعات پایه حالا از روی رویداد دامین ساخته می‌شود؛
/// هر عملیات دقیقاً یک ردیف با همان متن، دسته و کاربر قبلی می‌نویسد.
/// </summary>
public class ChangeLogEventParityTests
{
    private static Task<int> CountAsync(FacilityTestHost host) => host.Db(db => db.ChangeLogs.CountAsync());

    private static Task<ChangeLog> LastAsync(FacilityTestHost host) =>
        host.Db(db => db.ChangeLogs.OrderByDescending(l => l.Id).FirstAsync());

    [Fact]
    public async Task Reason_create_and_delete_each_write_one_log_without_company()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var before = await CountAsync(host);

        var created = (await host.As("admin", new CreateReasonCommand { Type = ReasonType.LoanCancel, Title = "بازنشستگی" })).Ok();
        Assert.Equal(before + 1, await CountAsync(host));
        var add = await LastAsync(host);
        Assert.Equal((ChangeLogCategory.Company, "افزودن به فهرست اطلاعات پایه", "بازنشستگی"), (add.Category, add.Action, add.Details));
        Assert.Null(add.CompanyId);

        (await host.As("admin", new DeleteReasonCommand(created.Id))).Ok();
        Assert.Equal(before + 2, await CountAsync(host));
        var del = await LastAsync(host);
        Assert.Equal(("حذف از فهرست اطلاعات پایه", "بازنشستگی"), (del.Action, del.Details));
    }

    [Fact]
    public async Task Basic_info_update_logs_settings_snapshot_before_and_after()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var info = (await host.As("admin", new GetBasicInfoQuery(1))).Ok();
        var before = await CountAsync(host);

        (await host.As("admin", new UpdateBasicInfoCommand { SchemeId = 1, MaxPlansPerCompany = 3, RowVersion = info.RowVersion })).Ok();

        Assert.Equal(before + 1, await CountAsync(host));
        var log = await LastAsync(host);
        Assert.Equal("ویرایش اطلاعات پایه", log.Action);
        Assert.StartsWith("تنظیمات طرح", log.Details);
        Assert.Contains($"\"maxPlansPerCompany\":{info.MaxPlansPerCompany}", log.Before);
        Assert.Contains("\"maxPlansPerCompany\":3", log.After);
    }

    [Fact]
    public async Task Personnel_create_then_approve_write_one_log_each()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var before = await CountAsync(host);

        var person = (await host.As("hr.alfa", new CreatePersonnelCommand
        {
            CompanyId = host.Alfa, FullName = "کاوه یزدانی", NationalCode = "1234567891", Mobile = "09121112233",
            PersonnelCode = "P900", HireDate = new DateOnly(2024, 1, 1), Priority = 7,
        })).Ok();
        Assert.Equal(before + 1, await CountAsync(host));
        var intro = await LastAsync(host);
        Assert.Equal((ChangeLogCategory.Personnel, "معرفی پرسنل"), (intro.Category, intro.Action));
        Assert.StartsWith("کاوه یزدانی (", intro.Details);
        Assert.Equal(host.Alfa, intro.CompanyId);

        Assert.Equal(1, (await host.As("manager", new DecidePersonnelCommand { PersonnelIds = [person.Id], Decision = DecisionType.Approve })).Ok());
        Assert.Equal(before + 2, await CountAsync(host));
        var decided = await LastAsync(host);
        Assert.Equal(("تأیید پرسنل", "کاوه یزدانی"), (decided.Action, decided.Details));
    }

    [Fact]
    public async Task Bulk_import_writes_one_summary_log_not_one_per_person()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var csv = "نام و نام خانوادگی,کد ملی,موبایل,کد پرسنلی,تاریخ استخدام,اولویت تخصیص\n" +
                  "کاوه یزدانی,1234567891,09121112233,P900,1403/02/15,1\n" +
                  "سمیرا رادان,123,09121112234,P901,1403/02/15,2\n";
        var before = await CountAsync(host);

        var result = (await host.As("hr.alfa", new ImportPersonnelCommand { CompanyId = host.Alfa, File = TestData.Csv(csv) })).Ok();

        Assert.Equal(1, result.Accepted);
        Assert.Equal(before + 1, await CountAsync(host));
        var log = await LastAsync(host);
        Assert.Equal("بارگذاری گروهی پرسنل", log.Action);
        Assert.Contains($"{PersianText.Number(1)} نفر از {PersianText.Number(2)} ردیف", log.Details);
    }

    [Fact]
    public async Task Company_balances_write_restorable_log_only_when_something_changed()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var balances = (await host.As("branch", new GetCompanyBalancesQuery(host.Beta))).Ok();
        var month = balances.Months[1].Month;
        var before = await CountAsync(host);

        var saved = (await host.As("branch", new UpdateCompanyBalancesCommand
        {
            CompanyId = host.Beta, RowVersion = balances.RowVersion, Months = [new() { Month = month, AverageBalance = 2_000_000_000 }],
        })).Ok();
        Assert.Equal(before + 1, await CountAsync(host));
        var log = await LastAsync(host);
        Assert.Equal("ثبت میانگین موجودی", log.Action);
        Assert.Equal("balances", log.RestoreKind);
        Assert.True(log.CanRestore);

        // همان مقدار دوباره ← هیچ ماهی عوض نشده ← ردیف جدید نمی‌آید
        (await host.As("branch", new UpdateCompanyBalancesCommand
        {
            CompanyId = host.Beta, RowVersion = saved.RowVersion, Months = [new() { Month = month, AverageBalance = 2_000_000_000 }],
        })).Ok();
        Assert.Equal(before + 1, await CountAsync(host));
    }

    [Fact]
    public async Task Company_delete_writes_one_log_with_name_and_description()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var before = await CountAsync(host);

        Assert.True((await host.As("admin", new DeleteCompanyCommand { Id = host.Beta, Description = "ثبت اشتباه" })).Ok());

        Assert.Equal(before + 1, await CountAsync(host));
        var log = await LastAsync(host);
        Assert.Equal("حذف شرکت", log.Action);
        Assert.EndsWith(" — ثبت اشتباه", log.Details);
        Assert.Equal(host.Beta, log.CompanyId);
    }
}
