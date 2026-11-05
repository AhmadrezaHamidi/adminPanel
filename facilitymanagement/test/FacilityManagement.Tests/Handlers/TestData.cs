#nullable enable
using FacilityManagement.Application.Handler.Shared;
using OmidBank.Common.Base.Shared;
using Microsoft.AspNetCore.Http;

namespace FacilityManagement.Tests.Handlers;

public static class TestData
{
    /// <summary>IFormFile مثل فایلی که ASP.NET Core از فرم می‌سازد.</summary>
    public static IFormFile File(Stream content, string name, string contentType) =>
        new FormFile(content, 0, content.Length, "file", name) { Headers = new HeaderDictionary(), ContentType = contentType };

    public static IFormFile File(byte[] content, string name, string contentType) => File(new MemoryStream(content), name, contentType);

    public static IFormFile Pdf(string name = "letter.pdf", int size = 2048) => File(new byte[size], name, "application/pdf");

    public static IFormFile Csv(string content, string name = "personnel.csv") =>
        File(System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(content)).ToArray(), name, "text/csv");

    /// <summary>XML شیت اول یک فایل xlsx خروجی (متن‌ها inlineStr و بدون escape فارسی‌اند، پس Contains کافی است).</summary>
    public static string SheetXml(byte[] xlsx)
    {
        using var zip = new System.IO.Compression.ZipArchive(new MemoryStream(xlsx), System.IO.Compression.ZipArchiveMode.Read);
        using var reader = new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open(), System.Text.Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>محتوای فایلی که سرویس دانلود/خروجی برگردانده است.</summary>
    public static byte[] Read(this InMemoryFileStorage storage, FileContentDto file)
    {
        using var buffer = new MemoryStream();
        file.Content.CopyTo(buffer);
        return buffer.ToArray();
    }

    public static T Ok<T>(this BaseMessageResponse<T> r)
    {
        Assert.True(r.IsSuccess, $"{r.StatusCode}: {r.Message}");
        return r.Data!;
    }

    /// <summary>status = کد HTTP که کنترلر برمی‌گرداند (FacilityStatus.ToHttp)؛ مثل قبل ۴۰۰، ۴۰۳، ۴۰۴، ۴۰۹، ۴۲۲.</summary>
    public static void Fails<T>(this BaseMessageResponse<T> r, int status, string? messagePart = null)
    {
        Assert.False(r.IsSuccess);
        Assert.Equal(status, FacilityStatus.ToHttp(r.StatusCode));
        if (messagePart != null) Assert.Contains(messagePart, r.Message);
    }
}
