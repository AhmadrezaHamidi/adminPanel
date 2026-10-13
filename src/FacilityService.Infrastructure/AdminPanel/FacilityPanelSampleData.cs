using System.Text;
using FacilityService.Application.AdminPanel.Data;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Infrastructure.AdminPanel;

/// <summary>شناسه‌های دادهٔ نمونه (برای تست‌ها و انتساب نقش‌های شرکت در Identity).</summary>
public sealed record FacilityPanelSampleIds(long Alfa, long Beta, long Gamma, IReadOnlyDictionary<string, long> People);

/// <summary>
/// دادهٔ نمونهٔ پنل (فقط توسعه و تست) — همان دادهٔ بک‌اند شبیه‌سازی‌شدهٔ فرانت (frontend/src/mock/state.ts):
///   شرکت آلفا و بتا در شعبهٔ ۱۵۰۰۰۲، گاما در ۱۵۰۰۰۳؛ قرارداد ۳ ماه پیش؛ روز افتتاح آلفا و بتا = امروز (مجاز)، گاما روز دیگر.
///   ۸ پرسنل (تأییدشده، در انتظار، ردشده) و ۳ درخواست وام (در انتظار مدیر، در انتظار اعتبارات).
/// ثبت‌کننده‌ها همان کاربران نمونهٔ Identity با همان شناسه‌اند (branch=3، branch2=4، manager=5، hr.alfa=6).
/// روی دیتابیس تازه شناسهٔ شرکت‌ها ۱، ۲ و ۳ می‌شود (کاربران manager و hr.alfa به شرکت ۱، manager3 به ۳).
/// </summary>
public static class FacilityPanelSampleData
{
    public static async Task<FacilityPanelSampleIds> SeedAsync(FacilityPanelDbContext db, DateOnly today, DateTime now,
        IFacilityFileStorage? files = null, CancellationToken ct = default)
    {
        var settings = await db.SchemeSettings.Include(s => s.Plans).SingleAsync(ct);
        var qard12 = settings.Plans.Single(p => p.ContractType == ContractType.QardHasan && p.TermMonths == 12).Id;
        var murabaha12 = settings.Plans.Single(p => p.ContractType == ContractType.Murabaha && p.TermMonths == 12 && p.Rate == 5).Id;
        var branchUser = new Registrar(3, "کارشناس شعبه بازار", "399", "شعبه بازار تهران", "150002");
        var branch2User = new Registrar(4, "کارشناس شعبه ونک", "402", "شعبه ونک", "150003");
        var manager = new Registrar(5, "مدیر شرکت آلفا", "501", "شعبه بازار تهران", "150002");
        var hr = new Registrar(6, "منابع انسانی آلفا", "502", "شعبه بازار تهران", "150002");

        var contract = Jalali.AddMonths(today, -3);
        var (cy, cm, cd) = Jalali.Of(contract);
        var otherDay = Jalali.ToDate(cy, cm, cd % 28 + 1);
        var months = Jalali.ContractMonths(contract);

        async Task<StoredFile?> Agreement(string company, Registrar by)
        {
            if (files == null) return null;
            var content = SamplePdf($"Tafahom-name {company}");
            var key = await files.PutAsync("agreement.pdf", "application/pdf", content, ct);
            var stored = new StoredFile("agreement.pdf", "application/pdf", content.LongLength, key, now, by.UserName);
            db.Files.Add(stored);
            return stored;
        }

        async Task<Company> NewCompany(string name, string nid, string branch, DateOnly opening, Registrar by, int[] plans, bool sepah, long[] averages)
        {
            var c = Company.Create(settings.SchemeId, nid, branch,
                new CompanyData(name, $"NM-{nid[..3]}", $"0100{nid[..6]}", contract, opening, sepah, plans), settings.MaxPlansPerCompany, by, now,
                await Agreement(nid, by));
            c.SetBalances(averages.Select((a, i) => (months[i], (long?)a)).ToList(), by, now);
            db.Companies.Add(c);
            return c;
        }

        var alfa = await NewCompany("شرکت آلفا", "10101010101", "150002", contract, branchUser, [qard12, murabaha12], true, [5_000_000_000, 6_000_000_000, 7_000_000_000]);
        var beta = await NewCompany("شرکت بتا", "20202020202", "150002", contract, branchUser, [qard12], false, [1_000_000_000]);
        var gamma = await NewCompany("شرکت گاما", "30303030303", "150003", otherDay, branch2User, [qard12], true, [3_000_000_000, 3_000_000_000]);
        await db.SaveChangesAsync(ct);

        var n = 100;
        Personnel Person(Company c, string name, string code, PersonnelStatus status, int priority, Registrar by)
        {
            n++;
            var p = Personnel.Create(c.Id, new PersonnelData(name, $"00{n}12345", $"0912{n}0000", code, new DateOnly(2023, 4, 10), priority).Normalize(today), by, now);
            if (status != PersonnelStatus.PendingManager)
                p.TryDecide(status == PersonnelStatus.Approved, status == PersonnelStatus.Rejected ? "اطلاعات نادرست" : null, null, manager, now);
            db.Personnel.Add(p);
            return p;
        }
        var people = new[]
        {
            Person(alfa, "علی محمدی", "P101", PersonnelStatus.Approved, 1, hr),
            Person(alfa, "زهرا احمدی", "P102", PersonnelStatus.Approved, 2, hr),
            Person(alfa, "رضا کریمی", "P103", PersonnelStatus.Approved, 3, hr),
            Person(alfa, "مریم حسینی", "P104", PersonnelStatus.Approved, 4, hr),
            Person(alfa, "حسین رضایی", "P105", PersonnelStatus.PendingManager, 5, hr),
            Person(alfa, "نرگس موسوی", "P106", PersonnelStatus.Rejected, 6, hr),
            Person(gamma, "امیر نوری", "G201", PersonnelStatus.Approved, 1, branch2User),
            Person(gamma, "سارا جعفری", "G202", PersonnelStatus.Approved, 2, branch2User),
        };
        await db.SaveChangesAsync(ct);

        // درخواست‌ها: علی در انتظار مدیر؛ زهرا و امیر در انتظار اعتبارات
        void Batch(Company c, Personnel p, long amount, bool managerApproved)
        {
            var b = new LoanBatch(c.Id, c.BranchCode, qard12, AllocationMode.Single, today, null, hr, now);
            var r = b.Add(p.Id, amount, 1, hr, now);
            if (managerApproved) r.TryDecide(ApprovalStage.Manager, true, false, null, null, manager, now);
            db.LoanBatches.Add(b);
        }
        Batch(alfa, people[0], 50_000_000, false);
        Batch(alfa, people[1], 40_000_000, true);
        Batch(gamma, people[6], 30_000_000, true);
        await db.SaveChangesAsync(ct);

        return new FacilityPanelSampleIds(alfa.Id, beta.Id, gamma.Id, people.ToDictionary(p => p.FullName, p => p.Id));
    }

    /// <summary>یک PDF یک‌صفحه‌ای معتبر (برای فایل‌های نمونه در Minio).</summary>
    public static byte[] SamplePdf(string text)
    {
        var stream = $"BT /F1 18 Tf 72 720 Td ({text}) Tj ET";
        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {stream.Length} >>\nstream\n{stream}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
        ];
        var sb = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(sb.ToString()));
            sb.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }
        var xref = Encoding.ASCII.GetByteCount(sb.ToString());
        sb.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }
}
