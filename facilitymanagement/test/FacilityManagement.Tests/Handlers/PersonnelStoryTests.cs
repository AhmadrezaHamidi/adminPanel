
namespace FacilityManagement.Tests.Handlers;

/// <summary>تب «پرسنل شرکت» — US-E1..E3 روی Handlerهای واقعی. پرسنل چرخهٔ تأیید ندارد؛ بارگذاری گروهی همه یا هیچ است.</summary>
public class PersonnelStoryTests
{
    private static CreatePersonnelCommand New(long companyId, string nationalCode = "1234567891") => new()
    {
        CompanyId = companyId, FullName = "کاوه یزدانی", NationalCode = nationalCode, Mobile = "09121112233",
        PersonnelCode = "P900", HireDate = new DateOnly(2024, 1, 1), Priority = 7,
    };

    [Fact]
    public async Task US_E1_hr_sees_only_own_company_and_everyone_is_active()
    {
        await using var host = await FacilityTestHost.CreateAsync();

        var mine = (await host.As("hr.alfa", new SearchPersonnelQuery { CompanyId = host.Alfa })).Ok();
        Assert.Equal(6, mine.TotalCount);
        Assert.Equal(1, mine.Items[0].Priority);
        (await host.As("hr.alfa", new SearchPersonnelQuery { CompanyId = host.Gamma })).Fails(404);

        // چرخهٔ تأیید حذف شد: شعبهٔ دیجیتال همان ۶ نفر فعال را می‌بیند
        var digital = (await host.As("digital", new SearchPersonnelQuery { CompanyId = host.Alfa })).Ok();
        Assert.All(digital.Items, p => Assert.Equal(PersonnelStatus.Approved, p.Status));
        Assert.Equal(6, digital.TotalCount);
        (await host.As("digital", new GetPersonnelQuery(host.People["حسین رضایی"]))).Ok();
        (await host.As("manager3", new GetPersonnelQuery(host.People["علی محمدی"]))).Fails(404);
    }

    [Fact]
    public async Task US_E2_manual_introduction_is_active_at_once_and_validates_fields_and_duplicates()
    {
        await using var host = await FacilityTestHost.CreateAsync();

        var created = (await host.As("hr.alfa", New(host.Alfa))).Ok();
        Assert.Equal(PersonnelStatus.Approved, created.Status);
        Assert.Single(created.History);

        (await host.As("hr.alfa", New(host.Alfa))).Fails(400, "کد ملی");
        (await host.As("hr.alfa", New(host.Alfa, "1234567890"))).Fails(400, "کد ملی معتبر نیست"); // رقم کنترل نادرست (F-0.4.2)
        (await host.As("hr.alfa", New(host.Alfa, "1111111111"))).Fails(400, "کد ملی معتبر نیست"); // رقم کنترل درست ولی ارقام تکراری
        (await host.As("hr.alfa", New(host.Alfa, "2234567890") with { HireDate = FacilityTestHost.Today.AddDays(1) })).Fails(400, "آینده");
        (await host.As("hr.alfa", New(host.Alfa, "3234567891") with { FullName = "John" })).Fails(400, "فارسی");
        (await host.As("hr.alfa", New(host.Gamma, "4234567892"))).Fails(404);
        (await host.As("branch", New(host.Alfa, "5234567893"))).Fails(404);
    }

    private const string Header = "نام و نام خانوادگی,کد ملی,موبایل,کد پرسنلی,تاریخ استخدام,اولویت تخصیص\n";

    [Fact]
    public async Task US_E2_import_rejects_the_whole_file_when_any_row_is_wrong()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var csv = Header +
                  "کاوه یزدانی,۱۲۳۴۵۶۷۸۹۱,09121112233,P900,1403/02/15,1\n" +
                  "سمیرا رادان,123,09121112234,P901,1403/02/15,2\n" +
                  "پویا مرادی,1234567891,09121112235,P902,1499/99/99,3\n" +
                  "تکرار کاوه,1234567891,09121112236,P903,1403/02/15,4\n";
        var rejected = await host.As("hr.alfa", new ImportPersonnelCommand { CompanyId = host.Alfa, File = TestData.Csv(csv) });
        Assert.Equal(422, FacilityStatus.ToHttp(rejected.StatusCode));
        Assert.Contains("هیچ فردی ثبت نشد", rejected.Message);
        Assert.Equal(4, rejected.Data!.TotalRows);
        Assert.Equal(0, rejected.Data.Accepted);
        Assert.Equal(new[] { 3, 4, 5 }, rejected.Data.Errors.Select(e => e.Row));
        // ردیف سالم (کاوه) هم ثبت نشده است
        Assert.Empty((await host.As("hr.alfa", new SearchPersonnelQuery { CompanyId = host.Alfa, Term = "کاوه" })).Ok().Items);
        Assert.Equal(3, (await host.As("hr.alfa", new GetPersonnelImportQuery(rejected.Data.BatchId))).Ok().Errors.Count);

        // همان فایل پس از اصلاح: همه ثبت و مستقیم فعال
        var fixedCsv = Header +
                       "کاوه یزدانی,۱۲۳۴۵۶۷۸۹۱,09121112233,P900,1403/02/15,1\n" +
                       "سمیرا رادان,5551234568,09121112234,P901,1403/02/15,2\n";
        var result = (await host.As("hr.alfa", new ImportPersonnelCommand { CompanyId = host.Alfa, File = TestData.Csv(fixedCsv) })).Ok();
        Assert.Equal(2, result.Accepted);
        Assert.Empty(result.Errors);
        var kaveh = (await host.As("hr.alfa", new SearchPersonnelQuery { CompanyId = host.Alfa, Term = "کاوه" })).Ok().Items.Single();
        Assert.Equal(new DateOnly(2024, 5, 4), kaveh.HireDate);
        Assert.Equal(PersonnelStatus.Approved, kaveh.Status);

        var xlsx = XlsxBuilder.Build(new[] {
            new[] { "نام و نام خانوادگی", "کد ملی", "موبایل", "کد پرسنلی", "تاریخ استخدام", "اولویت تخصیص" },
            new[] { "لیلا صدری", "9876543210", "09351234567", "X1", "1402/11/01", "3" },
        });
        var fromExcel = (await host.As("hr.alfa", new ImportPersonnelCommand
        {
            CompanyId = host.Alfa, File = TestData.File(xlsx, "people.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"),
        })).Ok();
        Assert.Equal(1, fromExcel.Accepted);

        (await host.As("hr.alfa", new ImportPersonnelCommand { CompanyId = host.Alfa, File = TestData.Pdf() })).Fails(400, "فرمت");
    }

    [Fact]
    public async Task US_E2_template_is_an_xlsx_link_that_the_import_reads_back()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var link = (await host.As("hr.alfa", new GetPersonnelImportTemplateQuery())).Ok();
        Assert.Equal("personnel-sample.xlsx", link.FileName);
        var template = host.Files.Read(link);
        var result = (await host.As("hr.alfa", new ImportPersonnelCommand
        {
            CompanyId = host.Alfa, File = TestData.File(template, "personnel-sample.xlsx", link.ContentType),
        })).Ok();
        Assert.Equal(1, result.Accepted);
    }

    [Fact]
    public async Task US_E2_legacy_xls_import_reads_text_numbers_and_excel_dates()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        // Fixtures/personnel.xls با xlwt ساخته شده (BIFF8): متن فارسی، کد ملی عددی، تاریخ اکسل و یک ردیف با موبایل نامعتبر.
        // ردیف‌های ۲ و ۳ بدون خطا خوانده می‌شوند (کد ملی عددی و تاریخ اکسل)؛ ردیف ۴ خطا دارد، پس طبق «همه یا هیچ» کل فایل رد می‌شود.
        var xls = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "personnel.xls"));
        var result = await host.As("hr.alfa", new ImportPersonnelCommand { CompanyId = host.Alfa, File = TestData.File(xls, "personnel.xls", "application/vnd.ms-excel") });
        Assert.Equal(422, FacilityStatus.ToHttp(result.StatusCode));
        Assert.Equal(3, result.Data!.TotalRows);
        Assert.Equal(4, Assert.Single(result.Data.Errors).Row);
        Assert.Empty((await host.As("hr.alfa", new SearchPersonnelQuery { CompanyId = host.Alfa, Term = "بهرام" })).Ok().Items);

        (await host.As("hr.alfa", new ImportPersonnelCommand { CompanyId = host.Alfa, File = TestData.File(new byte[2048], "broken.xls", "application/vnd.ms-excel") })).Fails(400, "همخوانی ندارد"); // FILE-04: امضای xls ندارد
    }

    [Fact]
    public async Task US_E3_active_person_is_edited_and_admin_can_restore_the_edit_but_used_person_is_locked()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var person = (await host.As("hr.alfa", new GetPersonnelQuery(host.People["نرگس موسوی"]))).Ok();
        Assert.Equal(PersonnelStatus.Approved, person.Status);

        var edited = (await host.As("hr.alfa", new UpdatePersonnelCommand
        {
            Id = person.Id, FullName = person.FullName, NationalCode = person.NationalCode, Mobile = "09129998877",
            PersonnelCode = person.PersonnelCode, HireDate = person.HireDate, Priority = person.Priority, RowVersion = person.RowVersion,
        })).Ok();
        Assert.Equal("09129998877", edited.Mobile);
        Assert.Equal(PersonnelStatus.Approved, edited.Status);

        var log = (await host.As("admin", new SearchChangeLogsQuery { Term = "ویرایش پرسنل" })).Ok().Items.Single();
        Assert.True(log.CanRestore);
        (await host.As("admin", new RestoreChangeCommand { Id = log.Id, Description = "شماره اشتباه وارد شد" })).Ok();
        Assert.Equal(person.Mobile, (await host.As("hr.alfa", new GetPersonnelQuery(person.Id))).Ok().Mobile);

        // «علی» در درخواست وام است ← ویرایش و حذف قفل
        var ali = (await host.As("hr.alfa", new GetPersonnelQuery(host.People["علی محمدی"]))).Ok();
        Assert.True(ali.IsLocked);
        (await host.As("hr.alfa", new DeletePersonnelCommand { Id = ali.Id, Description = "ترک خدمت کرده", File = TestData.Pdf() })).Fails(400, "درخواست وام");
    }

    [Fact]
    public async Task Restore_is_refused_when_the_person_was_edited_again()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var person = (await host.As("hr.alfa", new GetPersonnelQuery(host.People["نرگس موسوی"]))).Ok();
        UpdatePersonnelCommand Edit(PersonnelDetailsDto p, string mobile) => new()
        {
            Id = p.Id, FullName = p.FullName, NationalCode = p.NationalCode, Mobile = mobile,
            PersonnelCode = p.PersonnelCode, HireDate = p.HireDate, Priority = p.Priority, RowVersion = p.RowVersion,
        };
        var first = (await host.As("hr.alfa", Edit(person, "09120000001"))).Ok();
        (await host.As("hr.alfa", Edit(first, "09120000002"))).Ok();

        var older = (await host.As("admin", new SearchChangeLogsQuery { Term = "ویرایش پرسنل" })).Ok().Items.OrderBy(l => l.Id).First();
        (await host.As("admin", new RestoreChangeCommand { Id = older.Id, Description = "برگرداندن ویرایش اول" })).Fails(400, "دوباره ویرایش شده");
        Assert.Equal("09120000002", (await host.As("hr.alfa", new GetPersonnelQuery(person.Id))).Ok().Mobile);
    }

    [Fact]
    public async Task Delete_requires_letter_and_admin_can_restore_it_from_change_log()
    {
        await using var host = await FacilityTestHost.CreateAsync();
        var id = host.People["مریم حسینی"];
        (await host.As("hr.alfa", new DeletePersonnelCommand { Id = id, Description = "ترک خدمت کرده" })).Fails(400, "فایل");
        Assert.True((await host.As("hr.alfa", new DeletePersonnelCommand { Id = id, Description = "ترک خدمت کرده", File = TestData.Pdf() })).Ok());
        (await host.As("hr.alfa", new GetPersonnelQuery(id))).Fails(404);

        var log = (await host.As("admin", new SearchChangeLogsQuery { Term = "حذف پرسنل" })).Ok().Items.Single();
        Assert.True(log.CanRestore);                       // Q16: حذف پرسنل قابل بازگردانی است
        // فیدبک میثاق: کاربر غیرسراسری فقط کارهای خودش را می‌بیند؛ حذفِ منابع انسانی برای مدیر شرکت دیده نمی‌شود
        Assert.Empty((await host.As("manager", new SearchChangeLogsQuery { Term = "حذف پرسنل" })).Ok().Items);

        (await host.As("admin", new RestoreChangeCommand { Id = log.Id, Description = "حذف اشتباه بود" })).Ok();
        Assert.Equal(PersonnelStatus.Approved, (await host.As("hr.alfa", new GetPersonnelQuery(id))).Ok().Status);
        (await host.As("admin", new RestoreChangeCommand { Id = log.Id, Description = "حذف اشتباه بود" })).Fails(400, "قبلاً");
    }
}

/// <summary>ساخت xlsx حداقلی (SpreadsheetML) برای تست خوانندهٔ اکسل.</summary>
internal static class XlsxBuilder
{
    public static byte[] Build(string[][] rows)
    {
        using var ms = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            void Add(string name, string xml)
            {
                using var w = new StreamWriter(zip.CreateEntry(name).Open());
                w.Write(xml);
            }
            Add("[Content_Types].xml", "<?xml version=\"1.0\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"/>");
            var strings = rows.SelectMany(r => r).Distinct().ToList();
            Add("xl/sharedStrings.xml", "<?xml version=\"1.0\"?><sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
                string.Concat(strings.Select(s => $"<si><t>{System.Security.SecurityElement.Escape(s)}</t></si>")) + "</sst>");
            var sheet = string.Concat(rows.Select((r, i) => $"<row r=\"{i + 1}\">" +
                string.Concat(r.Select((c, j) => $"<c r=\"{(char)('A' + j)}{i + 1}\" t=\"s\"><v>{strings.IndexOf(c)}</v></c>")) + "</row>"));
            Add("xl/worksheets/sheet1.xml", "<?xml version=\"1.0\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>" + sheet + "</sheetData></worksheet>");
        }
        return ms.ToArray();
    }
}
