namespace AdminPanel.E2E.Infrastructure;

/// <summary>تنظیمات اجرا از e2e.settings.json؛ هر مقدار با متغیر محیطی E2E_* قابل جایگزینی است.</summary>
public sealed record E2ESettings(string BaseUrl, string FacilityDatabase, string IdentityConnectionString, string ReportDirectory)
{
    public static E2ESettings Load()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "e2e.settings.json");
        var json = JsonNode.Parse(File.ReadAllText(file))!;
        string Get(string key) => Environment.GetEnvironmentVariable("E2E_" + key) ?? json[key]!.GetValue<string>();

        var root = RepositoryRoot();
        return new E2ESettings(
            Get("BaseUrl").TrimEnd('/'),
            Path.GetFullPath(Path.Combine(root, Get("FacilityDatabase").Replace("../", ""))),
            Get("IdentityConnectionString"),
            Path.GetFullPath(Path.Combine(root, "e2e", Get("ReportDirectory"))));
    }

    /// <summary>پوشه‌ای که هم e2e و هم facilityservice را دارد.</summary>
    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !(Directory.Exists(Path.Combine(dir.FullName, "e2e")) && Directory.Exists(Path.Combine(dir.FullName, "facilityservice"))))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("ریشهٔ مخزن پیدا نشد.");
    }
}
