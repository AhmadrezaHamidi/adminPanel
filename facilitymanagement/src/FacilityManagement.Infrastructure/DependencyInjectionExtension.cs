using FacilityManagement.Contracts.Services.Storage;
using FacilityManagement.Infrastructure.Services.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Minio;

namespace FacilityManagement.Infrastructure;

/// <summary>
/// ثبت لایهٔ زیرساخت (مثل IdentityService.Infrastructure.DependencyInjectionExtension).
/// Program.cs:  builder.Services.InfrastructureRegisterServices(builder.Configuration);
/// Repositoryها را FacilityManagement.IoC.DependencyContainer.RegisterServices با Scrutor ثبت می‌کند.
/// تنظیمات:
///   ConnectionStrings:FacilityConnection (یا FacilityPanel)
///   FacilityPanel:Provider   = SqlServer (پیش‌فرض) | Sqlite (فقط اجرای محلی؛ مثلاً "Data Source=facility-panel.db")
///   FacilityPanel:Minio      = { Endpoint: "minio:9000", AccessKey, SecretKey, Bucket: "facility-panel", UseSsl: false, Region,
///                                PublicEndpoint: "files.bank.ir", PublicUseSsl: true }
///                              PublicEndpoint (اختیاری): آدرسی که مرورگر Minio را با آن می‌بیند؛ لینک‌های دانلود با آن امضا می‌شوند.
///                              اگر Endpoint خالی باشد، فایل‌ها روی دیسک (FacilityPanel:FileRoot) — فقط برای توسعه؛
///                              لینک دانلود آن‌ها را LocalFilesController با امضای FacilityPanel:LocalFilesSecret سرو می‌کند
///                              (FacilityPanel:PublicBaseUrl = آدرس عمومی همین سرویس، اختیاری).
///   خروجی‌های اکسل در پوشهٔ facility-panel/exports/ ذخیره می‌شوند؛ روی باکت Lifecycle یک‌روزه برای این پیشوند بگذارید.
///
/// چرا Helper.Minio خود OmidBank.Common نه: آپلود آن byte[] می‌گیرد و لینک موقت (presigned) نمی‌دهد؛ تصمیم پروژه
/// «هیچ‌جا byte[] نه، دانلود با لینک Minio» است، پس کلاینت Minio همین‌جا با Stream و presigned URL پیاده شده است.
/// </summary>
public static class DependencyInjectionExtension
{
    public static IServiceCollection InfrastructureRegisterServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("FacilityConnection") ?? configuration.GetConnectionString("FacilityPanel")
                         ?? throw new InvalidOperationException("ConnectionStrings:FacilityConnection تنظیم نشده است.");
        var sqlite = string.Equals(configuration["FacilityPanel:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase);
        services.AddDbContext<FacilityDBContext>(options =>
        {
            if (sqlite) options.UseSqlite(connection);
            else options.UseSqlServer(connection, FacilityPanelModel.SqlServer);
        });
        services.AddScoped<FacilityDBContextInitialiser>();
        services.AddFacilityFileStorage(configuration);
        return services;
    }

    public static IServiceCollection AddFacilityFileStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var minio = configuration.GetSection("FacilityPanel:Minio");
        if (!string.IsNullOrWhiteSpace(minio["Endpoint"]))
        {
            services.AddSingleton<IFacilityFileStorage>(_ =>
            {
                IMinioClient Client(string endpoint, string? useSsl)
                {
                    IMinioClient client = new MinioClient()
                        .WithEndpoint(endpoint)
                        .WithCredentials(minio["AccessKey"], minio["SecretKey"])
                        .WithSSL(bool.TryParse(useSsl, out var ssl) && ssl);
                    if (!string.IsNullOrWhiteSpace(minio["Region"])) client = client.WithRegion(minio["Region"]);
                    return client.Build();
                }

                var internalClient = Client(minio["Endpoint"]!, minio["UseSsl"]);
                var publicClient = string.IsNullOrWhiteSpace(minio["PublicEndpoint"])
                    ? null
                    : Client(minio["PublicEndpoint"]!, minio["PublicUseSsl"] ?? minio["UseSsl"]);
                return new MinioFacilityFileStorage(internalClient, minio["Bucket"] ?? "facility-panel", publicClient);
            });
        }
        else
        {
            var root = configuration["FacilityPanel:FileRoot"] ?? Path.Combine(AppContext.BaseDirectory, "App_Data", "facility-files");
            services.AddSingleton<IFacilityFileStorage>(new LocalFacilityFileStorage(
                root, configuration["FacilityPanel:PublicBaseUrl"], configuration["FacilityPanel:LocalFilesSecret"]));
        }
        return services;
    }

    /// <summary>
    /// به‌روزرسانی دیتابیس هنگام شروع (مثل InitialiseDatabaseAsync در Identity):
    ///   SQL Server ← اعمال Migrationهای باقی‌مانده (جداول + دادهٔ اولیهٔ طرح نگین میثاق)
    ///   SQLite (فقط اجرای محلی) ← ساخت جداول از مدل و دادهٔ اولیه
    /// </summary>
    public static async Task InitialiseFacilityDatabaseAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FacilityDBContextInitialiser>().InitialiseAsync(ct);
    }

    /// <summary>فقط توسعه: دادهٔ نمونهٔ فرانت (FacilityPanel:SeedSampleData = true).</summary>
    public static async Task SeedFacilitySampleDataAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FacilityDBContextInitialiser>().SeedSampleDataAsync(ct);
    }
}
