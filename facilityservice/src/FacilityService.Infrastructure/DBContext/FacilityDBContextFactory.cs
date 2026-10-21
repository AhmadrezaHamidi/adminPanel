using Microsoft.EntityFrameworkCore.Design;

namespace FacilityService.Infrastructure.Contexts;

/// <summary>
/// فقط برای ابزار dotnet ef (ساخت Migration و اسکریپت). اتصال واقعی لازم نیست مگر برای «database update»:
///   FACILITY_PANEL_CONNECTION="Server=...;Database=Facility;..." dotnet ef database update -p src/FacilityService.Infrastructure
/// </summary>
public sealed class FacilityDBContextFactory : IDesignTimeDbContextFactory<FacilityDBContext>
{
    public FacilityDBContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("FACILITY_PANEL_CONNECTION")
                         ?? "Server=localhost;Database=Facility;Trusted_Connection=True;TrustServerCertificate=True";
        return new FacilityDBContext(new DbContextOptionsBuilder<FacilityDBContext>()
            .UseSqlServer(connection, FacilityPanelModel.SqlServer).Options);
    }
}
