using Microsoft.Extensions.Caching.Hybrid;
using OmidBank.BackOffice.Identity.Client;

namespace OmidBank.ResourceSample.Api.Reports;

/// <summary>
/// گزارش با فیلتر محدودهٔ داده: سراسری همه را می‌بیند، شعبه فقط شعبهٔ خودش، شرکت فقط شعبه‌های آن شرکت.
/// نتیجه به ازای هر محدوده (نه هر کاربر) در HybridCache است، پس کاربرهای یک شعبه یک مدخل مشترک دارند.
/// </summary>
public sealed class BranchReportService(IBranchReportSource source, HybridCache cache)
{
    public const string Tag = "reports:branch-summary";
    private static readonly HybridCacheEntryOptions Entry = new()
    {
        Expiration = TimeSpan.FromMinutes(2),
        LocalCacheExpiration = TimeSpan.FromSeconds(30)
    };

    public async Task<IReadOnlyList<BranchSummary>> GetAsync(PanelScope scope, string? scopeId, CancellationToken ct)
    {
        // محدودهٔ شعبه یا شرکت بدون شناسه یعنی داده‌ای نمی‌بیند (هرگز «همه» نه).
        if (scope != PanelScope.Global && string.IsNullOrWhiteSpace(scopeId))
            return [];

        return await cache.GetOrCreateAsync(
            $"{Tag}:v1:{scope}:{scopeId}",
            (source, scope, scopeId),
            static async (s, c) => Filter(await s.source.LoadAllAsync(c), s.scope, s.scopeId),
            Entry, [Tag], ct);
    }

    /// <summary>بعد از تغییر داده (مثلاً ثبت تسهیلات جدید) صدا زده می‌شود.</summary>
    public ValueTask InvalidateAsync(CancellationToken ct) => cache.RemoveByTagAsync(Tag, ct);

    internal static List<BranchSummary> Filter(IReadOnlyList<BranchSummary> rows, PanelScope scope, string? scopeId) =>
        scope switch
        {
            PanelScope.Global => [.. rows],
            PanelScope.Branch => [.. rows.Where(r => r.BranchCode == scopeId)],
            PanelScope.Company => [.. rows.Where(r => r.CompanyId == scopeId)],
            _ => []
        };
}
