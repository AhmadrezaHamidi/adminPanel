using FacilityService.Contracts.Persistence;
using FacilityService.Infrastructure;
using FacilityService.Infrastructure.DBContext;
using FacilityService.Infrastructure.Seed;
using FacilityService.Infrastructure.Services.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityService.Tests.Handlers;

/// <summary>
/// ذخیرهٔ فایل در Minio (یا هر سرور سازگار با S3). اجرا:
///   FACILITY_TEST_S3=localhost:9000 FACILITY_TEST_S3_KEY=... FACILITY_TEST_S3_SECRET=... dotnet test --filter MinioStorageTests
/// </summary>
public class MinioStorageTests
{
    private static IFacilityFileStorage Storage()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string>
        {
            ["ConnectionStrings:FacilityPanel"] = "Data Source=unused",
            ["FacilityPanel:Provider"] = "Sqlite",
            ["FacilityPanel:Minio:Endpoint"] = Environment.GetEnvironmentVariable("FACILITY_TEST_S3"),
            ["FacilityPanel:Minio:AccessKey"] = Environment.GetEnvironmentVariable("FACILITY_TEST_S3_KEY") ?? "test",
            ["FacilityPanel:Minio:SecretKey"] = Environment.GetEnvironmentVariable("FACILITY_TEST_S3_SECRET") ?? "testsecret",
            ["FacilityPanel:Minio:Bucket"] = "facility-panel-test",
            ["FacilityPanel:Minio:Region"] = "us-east-1",
        }).Build();
        return new ServiceCollection().AddFacilityPanelData(config).BuildServiceProvider().GetRequiredService<IFacilityFileStorage>();
    }

    [EnvFact("FACILITY_TEST_S3")]
    public async Task Put_link_and_read_round_trip_through_minio()
    {
        var storage = Storage();
        Assert.IsType<MinioFacilityFileStorage>(storage);
        var content = System.Text.Encoding.UTF8.GetBytes("نامهٔ لغو قرارداد");

        var key = await storage.PutAsync("نامه.PDF", "application/pdf", new MemoryStream(content), content.Length, default);
        Assert.StartsWith("facility-panel/", key);
        Assert.EndsWith(".pdf", key);
        await using (var read = await storage.OpenReadAsync(key, default))
        {
            using var buffer = new MemoryStream();
            await read!.CopyToAsync(buffer);
            Assert.Equal(content, buffer.ToArray());
        }

        // لینک موقت با نام فارسی فایل در هدر دانلود
        var url = await storage.GetDownloadUrlAsync(key, "نامه.pdf", "application/pdf", TimeSpan.FromMinutes(5), default);
        Assert.Contains("X-Amz-Signature", url);
        using var http = new HttpClient();
        var response = await http.GetAsync(url);
        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal(content, await response.Content.ReadAsByteArrayAsync());

        var export = await storage.PutAsync("out.xlsx", "application/octet-stream", new MemoryStream(content), content.Length, default, folder: "exports");
        Assert.StartsWith("facility-panel/exports/", export);

        Assert.Null(await storage.GetDownloadUrlAsync("facility-panel/2026/10/missing.pdf", "x.pdf", "application/pdf", TimeSpan.FromMinutes(1), default));
        Assert.Null(await storage.OpenReadAsync("../etc/passwd", default));
    }

    [Fact]
    public void Without_minio_endpoint_files_go_to_local_disk()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string>
        {
            ["ConnectionStrings:FacilityPanel"] = "Data Source=unused",
        }).Build();
        var storage = new ServiceCollection().AddFacilityPanelData(config).BuildServiceProvider().GetRequiredService<IFacilityFileStorage>();
        Assert.IsType<LocalFacilityFileStorage>(storage);
    }

    [Fact]
    public async Task Local_storage_gives_signed_links_that_expire_and_cannot_be_forged()
    {
        var root = Path.Combine(Path.GetTempPath(), "facility-local-" + Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new LocalFacilityFileStorage(root, "http://facility/", "secret");
            var key = await storage.PutAsync("letter.pdf", "application/pdf", new MemoryStream([1, 2, 3]), 3, default);
            var url = new Uri((await storage.GetDownloadUrlAsync(key, "نامه.pdf", "application/pdf", TimeSpan.FromMinutes(5), default))!);
            Assert.Equal("/Files/Local", url.AbsolutePath);
            var q = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(url.Query);

            Assert.NotNull(storage.ResolveSigned(q["key"]!, q["name"]!, q["type"]!, q["exp"]!, q["sig"]!));
            Assert.Null(storage.ResolveSigned(q["key"]!, "other.pdf", q["type"]!, q["exp"]!, q["sig"]!));          // نام دستکاری‌شده
            Assert.Null(storage.ResolveSigned(q["key"]!, q["name"]!, q["type"]!, "1", q["sig"]!));                 // منقضی
            Assert.Null(storage.ResolveSigned("../../etc/passwd", q["name"]!, q["type"]!, q["exp"]!, q["sig"]!));  // کلید دیگر
            Assert.Null(await storage.GetDownloadUrlAsync("2026/10/missing.pdf", "x.pdf", "application/pdf", TimeSpan.FromMinutes(1), default));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }
}
