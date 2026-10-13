using FacilityService.Infrastructure.AdminPanel;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Tests.Handlers;

/// <summary>
/// اسکریپت SQL Server جداول پنل باید با مدل EF یکی باشد. بعد از تغییر مدل:
///   UPDATE_SQL=1 dotnet test --filter SqlScriptTests
/// </summary>
public class SqlScriptTests
{
    private static string RepoFile(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AdminPanel.sln"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, relative);
    }

    [Fact]
    public void Schema_script_matches_ef_model()
    {
        using var db = new FacilityPanelDbContext(new DbContextOptionsBuilder<FacilityPanelDbContext>()
            .UseSqlServer("Server=.;Database=Facility;Trusted_Connection=True").Options);
        var script = "-- جداول پنل Facility (طرح نگین میثاق). تولیدشده از مدل EF (FacilityPanelModel) — دستی ویرایش نکن.\n" +
                     "-- به‌روزرسانی: UPDATE_SQL=1 dotnet test --filter SqlScriptTests\n\n" +
                     db.Database.GenerateCreateScript().Replace("\r\n", "\n").Trim() + "\n";
        var path = RepoFile("Database/Facility/01_facility_panel_schema.sql");
        if (Environment.GetEnvironmentVariable("UPDATE_SQL") == "1") File.WriteAllText(path, script);
        Assert.True(File.Exists(path), "اسکریپت وجود ندارد؛ با UPDATE_SQL=1 بساز.");
        Assert.Equal(script, File.ReadAllText(path).Replace("\r\n", "\n"));
    }
}
