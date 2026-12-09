using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Captcha;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Captcha.Options;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace OmidBank.BackOffice.Identity.UnitTest.Infrastructure;

/// <summary>
/// The captcha font comes from the assembly, not from the OS. On Linux SkiaSharp.NativeAssets.Linux.NoDependencies has
/// no fontconfig, so the OS fonts are never seen there: these tests pass on Linux/Docker only with the embedded font.
/// </summary>
public class CaptchaIssuerTests
{
    [Fact]
    public void the_font_is_the_embedded_dejavu_sans_bold_and_has_every_digit()
    {
        var typeface = CaptchaFont.Typeface;

        typeface.FamilyName.Should().Be("DejaVu Sans");
        typeface.IsBold.Should().BeTrue();
        using var font = new SKFont(typeface, 40);
        font.GetGlyphs("0123456789").Should().NotContain((ushort)0, "a missing glyph would draw nothing");
    }

    [Theory]
    [InlineData('0')]
    [InlineData('5')]
    [InlineData('8')]
    public void a_digit_drawn_with_the_captcha_font_leaves_ink(char digit)
    {
        using var bitmap = new SKBitmap(60, 60);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        using var font = new SKFont(CaptchaFont.Typeface, 40);

        canvas.DrawText(digit.ToString(), 10, 45, font, paint);

        DarkPixels(bitmap).Should().BeGreaterThan(100);
    }

    [Fact]
    public async Task the_issued_captcha_is_a_png_and_its_answer_is_kept_for_one_use()
    {
        var cache = new MemoryDistributedCache(Microsoft.Extensions.Options.Options.Create(new MemoryDistributedCacheOptions()));
        var issuer = new CaptchaIssuer(cache, Microsoft.Extensions.Options.Options.Create(new CaptchaOptions { Length = 6 }));
        var validator = new CaptchaValidator(cache, new ServiceCollection().BuildServiceProvider());

        var captcha = await issuer.IssueAsync(CancellationToken.None);

        using var image = SKBitmap.Decode(captcha.Image);
        image.Should().NotBeNull();
        image.Width.Should().Be(220);
        image.Height.Should().Be(80);

        var answer = await cache.GetStringAsync($"admin-panel:captcha:{captcha.Token:N}");
        answer.Should().MatchRegex("^[0-9]{6}$");
        (await validator.ValidateAsync(captcha.Token, answer, CancellationToken.None)).Should().BeTrue();
        (await validator.ValidateAsync(captcha.Token, answer, CancellationToken.None)).Should().BeFalse("one use only");
    }

    private static int DarkPixels(SKBitmap bitmap)
    {
        var count = 0;
        for (var y = 0; y < bitmap.Height; y++)
        for (var x = 0; x < bitmap.Width; x++)
            if (bitmap.GetPixel(x, y).Red < 128)
                count++;
        return count;
    }
}
