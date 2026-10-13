using FacilityService.Application.AdminPanel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Minio;

namespace FacilityService.Infrastructure.AdminPanel;

/// <summary>
/// Program.cs:  builder.Services.AddFacilityPanelData(builder.Configuration);
/// تنظیمات:
///   ConnectionStrings:FacilityPanel (یا Default)
///   FacilityPanel:Provider   = SqlServer (پیش‌فرض) | Sqlite (فقط اجرای محلی؛ مثلاً "Data Source=facility-panel.db")
///   FacilityPanel:Minio      = { Endpoint: "minio:9000", AccessKey, SecretKey, Bucket: "facility-panel", UseSsl: false, Region }
///                              اگر Endpoint خالی باشد، فایل‌ها روی دیسک (FacilityPanel:FileRoot) — فقط برای توسعه
/// </summary>
public static class FacilityPanelInfrastructureRegistration
{
    public static IServiceCollection AddFacilityPanelData(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("FacilityPanel") ?? configuration.GetConnectionString("Default")
                         ?? throw new InvalidOperationException("ConnectionStrings:FacilityPanel تنظیم نشده است.");
        var sqlite = string.Equals(configuration["FacilityPanel:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase);
        services.AddDbContext<FacilityPanelDbContext>(o =>
        {
            if (sqlite) o.UseSqlite(connection);
            else o.UseSqlServer(connection, sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));
        });
        services.AddScoped<IFacilityPanelDbContext>(sp => sp.GetRequiredService<FacilityPanelDbContext>());
        var minio = configuration.GetSection("FacilityPanel:Minio");
        if (!string.IsNullOrWhiteSpace(minio["Endpoint"]))
        {
            services.AddSingleton<IFacilityFileStorage>(_ =>
            {
                IMinioClient client = new MinioClient()
                    .WithEndpoint(minio["Endpoint"])
                    .WithCredentials(minio["AccessKey"], minio["SecretKey"])
                    .WithSSL(bool.TryParse(minio["UseSsl"], out var ssl) && ssl);
                if (!string.IsNullOrWhiteSpace(minio["Region"])) client = client.WithRegion(minio["Region"]);
                return new MinioFacilityFileStorage(client.Build(), minio["Bucket"] ?? "facility-panel");
            });
        }
        else
        {
            var root = configuration["FacilityPanel:FileRoot"] ?? Path.Combine(AppContext.BaseDirectory, "App_Data", "facility-files");
            services.AddSingleton<IFacilityFileStorage>(new LocalFacilityFileStorage(root));
        }
        return services;
    }

    /// <summary>
    /// فقط اجرای محلی با SQLite: ساخت جداول و دادهٔ اولیه. روی SQL Server اسکریپت‌های Database/Facility را اجرا کن.
    /// </summary>
    public static async Task InitializeFacilityPanelDevDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FacilityPanelDbContext>();
        if (!db.Database.IsSqlite()) return;
        await db.Database.EnsureCreatedAsync();
        await FacilityPanelSeed.EnsureSeedAsync(db);
    }
}
