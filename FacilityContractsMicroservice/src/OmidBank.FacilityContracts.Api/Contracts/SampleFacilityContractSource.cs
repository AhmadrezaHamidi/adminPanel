using System.Text;

namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>
/// دادهٔ نمونه تا API سامانهٔ قرارداد معلوم شود. فقط با FacilityContracts:UseSampleSource=true ثبت می‌شود
/// (Development و تست)، پس در Production بدون منبع واقعی سرویس بالا نمی‌آید.
/// </summary>
internal sealed class SampleFacilityContractSource : IFacilityContractSource
{
    private static readonly FacilityType[] Types = [new("NEGIN-OMID", "نگین امید"), new("NEGIN-ZARRIN", "نگین زرین")];

    private static readonly Branch[] Branches = [new("001", "شعبه مرکزی"), new("002", "شعبه ونک"), new("110", "شعبه اصفهان")];

    internal static readonly FacilityContract[] Rows =
    [
        Row("c-1", "0012345678", "09120000001", "علی", "رضایی", "F-1001", 0, 0, 500_000_000m, "CN-1001"),
        Row("c-2", "0012345678", "09120000001", "علی", "رضایی", "F-1002", 1, 0, 300_000_000m, "CN-1002"),
        Row("c-3", "0012345678", "09120000001", "علی", "رضایی", "F-1003", 0, 2, 200_000_000m, "CN-1003"),
        Row("c-4", "0098765432", "09120000002", "مریم", "احمدی", "F-2001", 1, 1, 750_000_000m, "CN-2001"),
        Row("c-5", "1234567890", "09120000003", "سارا", "کریمی", "F-3001", 0, 2, 120_000_000m, "CN-3001")
    ];

    public Task<ContractPage> SearchAsync(ContractQuery q, CancellationToken ct)
    {
        var rows = Rows.Where(r =>
                (q.FacilityTypeCode is null || r.FacilityTypeCode == q.FacilityTypeCode) &&
                (q.BranchCode is null || r.BranchCode == q.BranchCode) &&
                (q.NationalCode is null || r.NationalCode == q.NationalCode) &&
                (q.Mobile is null || r.Mobile == q.Mobile) &&
                (q.FacilityNumber is null || r.FacilityNumber == q.FacilityNumber))
            .ToList();
        var page = rows.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToList();
        return Task.FromResult(new ContractPage(page, rows.Count, q.Page, q.PageSize));
    }

    public Task<FacilityContract?> FindAsync(string id, CancellationToken ct) =>
        Task.FromResult(Rows.FirstOrDefault(r => r.Id == id));

    public Task<Stream?> OpenFileAsync(string id, CancellationToken ct) =>
        Task.FromResult<Stream?>(Rows.Any(r => r.Id == id) ? new MemoryStream(Pdf(id)) : null);

    public Task<IReadOnlyList<FacilityType>> FacilityTypesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<FacilityType>>(Types);

    public Task<IReadOnlyList<Branch>> BranchesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<Branch>>(Branches);

    internal static byte[] Pdf(string id) => Encoding.ASCII.GetBytes($"%PDF-1.4\n% sample contract {id}\n%%EOF\n");

    private static FacilityContract Row(string id, string nationalCode, string mobile, string first, string last,
        string facilityNumber, int type, int branch, decimal amount, string contractNumber) =>
        new(id, nationalCode, mobile, first, last, facilityNumber, Types[type].Code, Types[type].Title,
            Branches[branch].Code, Branches[branch].Name, amount, contractNumber, Pdf(id).Length);
}
