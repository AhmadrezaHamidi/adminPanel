using System.Text.RegularExpressions;
using FacilityManagement.Infrastructure.Services.Storage;

namespace FacilityManagement.Tests;

/// <summary>پنتست (Low): نام فایل کاربر نه در کلید ذخیره‌سازی می‌آید و نه خام نگه داشته می‌شود.</summary>
public class SafeFileNameTests
{
    [Theory]
    [InlineData("letter.pdf", "letter.pdf")]
    [InlineData("نامه\u200Cاداری.pdf", "نامه\u200Cاداری.pdf")]          // نیم‌فاصله می‌ماند
    [InlineData("../../etc/passwd.pdf", "passwd.pdf")]
    [InlineData("..\\..\\windows\\evil.pdf", "evil.pdf")]
    [InlineData("C:\\temp\\a.pdf", "a.pdf")]
    [InlineData("a<b>c:\"d|e?f*.pdf", "abcdef.pdf")]
    [InlineData("invoice\u202Efdp.exe.pdf", "invoicefdp.exe.pdf")]       // RLO حذف می‌شود
    [InlineData("a\r\nb\t c\0.pdf", "ab c.pdf")]
    [InlineData("   ...pdf", "file.pdf")]
    [InlineData(".pdf", "file.pdf")]
    [InlineData("", "file")]
    [InlineData(null, "file")]
    public void Cleans_the_display_name(string input, string expected) =>
        Assert.Equal(expected, SafeFileName.Of(input));

    [Fact]
    public void Long_names_are_cut_but_keep_the_extension()
    {
        var name = SafeFileName.Of(new string('x', 400) + ".pdf");
        Assert.Equal(SafeFileName.MaxLength, name.Length);
        Assert.EndsWith(".pdf", name);
    }

    [Fact]
    public async Task Storage_key_is_a_guid_and_never_contains_the_user_name()
    {
        var root = Path.Combine(Path.GetTempPath(), "facility-uuid-" + Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new LocalFacilityFileStorage(root);
            var key = await storage.PutAsync(SafeFileName.Of("../secret plan.pdf"), "application/pdf", new MemoryStream(new byte[] { 1 }), 1, default);
            Assert.Matches(new Regex(@"^\d{4}/\d{2}/[0-9a-f]{32}\.pdf$"), key);
            Assert.DoesNotContain("secret", key);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
