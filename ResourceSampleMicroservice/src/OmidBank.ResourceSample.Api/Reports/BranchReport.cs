namespace OmidBank.ResourceSample.Api.Reports;

/// <summary>یک ردیف گزارش: خلاصهٔ تسهیلات یک شعبه.</summary>
public sealed record BranchSummary(string BranchCode, string BranchName, string CompanyId, int ActiveFacilities,
    decimal TotalAmount);

/// <summary>منبع داده؛ در سرویس واقعی Repository روی دیتابیس است.</summary>
public interface IBranchReportSource
{
    Task<IReadOnlyList<BranchSummary>> LoadAllAsync(CancellationToken ct);
}

/// <summary>دادهٔ نمونه با تأخیر مصنوعی تا اثر کش دیده شود.</summary>
internal sealed class SampleBranchReportSource : IBranchReportSource
{
    private static readonly BranchSummary[] Rows =
    [
        new("1001", "شعبه مرکزی", "C-01", 42, 18_500_000_000m),
        new("1002", "شعبه ونک", "C-01", 17, 6_200_000_000m),
        new("2001", "شعبه اصفهان", "C-02", 23, 9_750_000_000m),
        new("3001", "شعبه شیراز", "C-03", 8, 2_100_000_000m)
    ];

    public async Task<IReadOnlyList<BranchSummary>> LoadAllAsync(CancellationToken ct)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(150), ct);
        return Rows;
    }
}
