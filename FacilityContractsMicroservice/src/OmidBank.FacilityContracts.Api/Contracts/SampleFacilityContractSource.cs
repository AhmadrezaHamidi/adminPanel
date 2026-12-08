using System.Text;

namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>
/// دادهٔ نمونه تا API سامانهٔ قرارداد معلوم شود. فقط با FacilityContracts:UseSampleSource=true ثبت می‌شود
/// (Development و تست)، پس در Production بدون منبع واقعی سرویس بالا نمی‌آید.
/// </summary>
internal sealed class SampleFacilityContractSource : IFacilityContractSource
{
    private static readonly FacilityType[] Types =
        [new("NEGIN-OMID", "نگین امید"), new("NEGIN-ZARRIN", "نگین زرین"), new("NEGIN-MISAGH", "نگین میثاق")];

    private static readonly Branch[] Branches =
        [new("001", "شعبه مرکزی"), new("002", "شعبه ونک"), new("110", "شعبه اصفهان"), new("210", "شعبه شیراز")];

    private static readonly (string First, string Last)[] People =
    [
        ("محمد", "حسینی"), ("زهرا", "محمدی"), ("رضا", "کاظمی"), ("فاطمه", "موسوی"), ("حسین", "جعفری"),
        ("نرگس", "رحیمی"), ("امیر", "صادقی"), ("لیلا", "نوری"), ("مهدی", "قاسمی"), ("سمیرا", "اکبری"),
        ("حمید", "شریفی"), ("الهام", "فراهانی")
    ];

    internal static readonly FacilityContract[] Rows =
    [
        Row("c-1", "0012345678", "09120000001", "علی", "رضایی", "F-1001", 0, 0, 500_000_000m, "CN-1001"),
        Row("c-2", "0012345678", "09120000001", "علی", "رضایی", "F-1002", 1, 0, 300_000_000m, "CN-1002"),
        Row("c-3", "0012345678", "09120000001", "علی", "رضایی", "F-1003", 0, 2, 200_000_000m, "CN-1003"),
        Row("c-4", "0098765432", "09120000002", "مریم", "احمدی", "F-2001", 1, 1, 750_000_000m, "CN-2001"),
        Row("c-5", "1234567890", "09120000003", "سارا", "کریمی", "F-3001", 0, 2, 120_000_000m, "CN-3001"),
        .. Generated()
    ];

    /// <summary>
    /// ۳۰ قرارداد دیگر برای نمایش فیلترها و صفحه‌بندی: ۱۲ نفر، چهار شعبه، سه نوع تسهیلات؛ بعضی افراد چند قرارداد
    /// (برای «دانلود همه»). همیشه همان داده (بدون Random) تا تست‌ها و دمو قابل تکرار باشند.
    /// </summary>
    private static IEnumerable<FacilityContract> Generated()
    {
        for (var i = 0; i < 30; i++)
        {
            var person = i % People.Length;
            var number = 4001 + i;
            yield return Row($"c-{6 + i}", NationalCodeOf(person), $"0935{1000000 + person * 7919:D7}",
                People[person].First, People[person].Last, $"F-{number}", i % Types.Length, (i + i / 4) % Branches.Length,
                (50 + (i * 37 % 20) * 25) * 10_000_000m, $"CN-{number}");
        }
    }

    /// <summary>کد ملی ساختگی ولی با رقم کنترل درست.</summary>
    private static string NationalCodeOf(int person)
    {
        var body = $"{200_000_001 + person * 13_579:D9}";
        var sum = body.Select((c, i) => (c - '0') * (10 - i)).Sum() % 11;
        return body + (sum < 2 ? sum : 11 - sum);
    }

    public Task<ContractPage> SearchAsync(ContractQuery q, CancellationToken ct)
    {
        var rows = Rows.Where(r =>
                (q.FacilityTypeCode is null || r.FacilityTypeCode == q.FacilityTypeCode) &&
                (q.BranchCode is null || r.BranchCode == q.BranchCode) &&
                (q.NationalCode is null || r.NationalCode == q.NationalCode) &&
                (q.Mobile is null || r.Mobile == q.Mobile) &&
                (q.FacilityNumber is null || r.FacilityNumber == q.FacilityNumber))
            .ToList();
        var page = rows.Skip((int)Math.Min((long)(q.Page - 1) * q.PageSize, int.MaxValue)).Take(q.PageSize).ToList(); // QA FCN-20: no int overflow
        return Task.FromResult(new ContractPage(page, rows.Count, q.Page, q.PageSize));
    }

    public Task<FacilityContract?> FindAsync(string id, CancellationToken ct) =>
        Task.FromResult(Rows.FirstOrDefault(r => r.Id == id));

    public Task<Stream?> OpenFileAsync(string id, CancellationToken ct) =>
        Task.FromResult<Stream?>(Rows.Any(r => r.Id == id) ? new MemoryStream(Pdf(id)) : null);

    public Task<IReadOnlyList<FacilityType>> FacilityTypesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<FacilityType>>(Types);

    public Task<IReadOnlyList<Branch>> BranchesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<Branch>>(Branches);

    /// <summary>یک PDF یک‌صفحه‌ای معتبر (با جدول xref درست) که شناسهٔ قرارداد را نشان می‌دهد.</summary>
    internal static byte[] Pdf(string id)
    {
        var text = $"BT /F1 18 Tf 72 720 Td (Sample facility contract {id}) Tj ET";
        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {text.Length} >>\nstream\n{text}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
        ];

        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(pdf.Length);
            pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        var xref = pdf.Length;
        pdf.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
            pdf.Append($"{offset:D10} 00000 n \n");
        pdf.Append($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    private static FacilityContract Row(string id, string nationalCode, string mobile, string first, string last,
        string facilityNumber, int type, int branch, decimal amount, string contractNumber) =>
        new(id, nationalCode, mobile, first, last, facilityNumber, Types[type].Code, Types[type].Title,
            Branches[branch].Code, Branches[branch].Name, amount, contractNumber, Pdf(id).Length);
}
