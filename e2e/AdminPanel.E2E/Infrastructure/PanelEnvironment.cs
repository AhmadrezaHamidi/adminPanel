using AdminPanel.E2E.Abilities.Database;
using AdminPanel.E2E.Reporting;

namespace AdminPanel.E2E.Infrastructure;

/// <summary>
/// محیط مشترک همهٔ سناریوها (xunit collection fixture): تنظیمات، پروب‌های دیتابیس و گزارش کل.
/// سناریوها روی یک دیتابیس مشترک کار می‌کنند، پس پشت‌سرهم اجرا می‌شوند (DisableParallelization).
/// </summary>
public sealed class PanelEnvironment : IDisposable
{
    public PanelEnvironment()
    {
        Settings = E2ESettings.Load();
        Probes = [new FacilitySqliteProbe(Settings.FacilityDatabase), new IdentitySqlServerProbe(Settings.IdentityConnectionString)];
    }

    public E2ESettings Settings { get; }
    public IReadOnlyList<IDatabaseProbe> Probes { get; }
    public RunReport Report { get; } = new();

    /// <summary>برچسب یکتای این اجرا؛ در نام داده‌های ساخته‌شده می‌آید تا در گزارش و دیتابیس پیدا شوند.</summary>
    public string RunTag { get; } = DateTime.Now.ToString("MMddHHmmss");

    public void Dispose() => Report.Write(Settings.ReportDirectory);
}

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class PanelCollection : ICollectionFixture<PanelEnvironment>
{
    public const string Name = "Live panel";
}

/// <summary>
/// سناریوی زنده: اگر سرویس‌های محلی بالا نباشند Skip می‌شود (به‌جای خطای گمراه‌کننده).
/// </summary>
public sealed class ScenarioAttribute : FactAttribute
{
    private static readonly Lazy<string?> Unavailable = new(Probe);

    public ScenarioAttribute()
    {
        if (Unavailable.Value is { } reason)
            Skip = reason;
    }

    private static string? Probe()
    {
        try
        {
            var settings = E2ESettings.Load();
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            var identity = http.GetAsync($"{settings.BaseUrl}/api/admin/Authentication/Generate").GetAwaiter().GetResult();
            if (!identity.IsSuccessStatusCode)
                return $"Identity از {settings.BaseUrl} جواب نداد ({(int)identity.StatusCode}). سرویس‌ها را بالا بیاور.";
            var facility = http.GetAsync($"{settings.BaseUrl}/api/facility/Approvals/PendingCounts").GetAwaiter().GetResult();
            if ((int)facility.StatusCode >= 500)
                return $"Facility از پروکسی جواب نداد ({(int)facility.StatusCode}). سرویس 5089 را بالا بیاور.";
            if (!File.Exists(settings.FacilityDatabase))
                return $"فایل دیتابیس Facility پیدا نشد: {settings.FacilityDatabase}";
            return null;
        }
        catch (Exception ex)
        {
            return $"محیط محلی در دسترس نیست: {ex.Message}";
        }
    }
}
