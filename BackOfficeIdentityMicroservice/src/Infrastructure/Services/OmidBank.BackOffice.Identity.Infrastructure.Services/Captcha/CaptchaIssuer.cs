using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Captcha.Options;
using SkiaSharp;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Captcha;

/// <summary>A random numeric captcha drawn as a PNG; the answer is kept in the distributed cache for one use.</summary>
public sealed class CaptchaIssuer(IDistributedCache cache, IOptions<CaptchaOptions> options) : ICaptchaIssuer
{
    private const int Width = 220;
    private const int Height = 80;

    public async Task<CaptchaResponse> IssueAsync(CancellationToken ct)
    {
        var length = Math.Clamp(options.Value.Length, 4, 8);
        var text = string.Concat(Enumerable.Range(0, length).Select(_ => (char)('0' + RandomNumberGenerator.GetInt32(10))));
        var token = Guid.NewGuid();

        await cache.SetStringAsync(CaptchaStore.Key(token), text, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(Math.Max(30, options.Value.ExpireSeconds))
        }, ct);

        return new CaptchaResponse(token, Draw(text));
    }

    private static byte[] Draw(string text)
    {
        using var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(new SKColor((byte)RandomNumberGenerator.GetInt32(235, 256), (byte)RandomNumberGenerator.GetInt32(235, 256), 255));

        using var paint = new SKPaint { IsAntialias = true };
        for (var i = 0; i < text.Length; i++)
        {
            paint.Color = RandomColor(10, 130);
            using var font = new SKFont { Size = RandomNumberGenerator.GetInt32(36, 47), Typeface = CaptchaFont.Typeface };
            canvas.Save();
            var x = 12 + i * (Width - 30) / text.Length;
            canvas.RotateDegrees(RandomNumberGenerator.GetInt32(-22, 23), x, 50);
            canvas.DrawText(text[i].ToString(), x, 55 + RandomNumberGenerator.GetInt32(-8, 9), font, paint);
            canvas.Restore();
        }

        // Curves through the digits (colour close to the digits so they are not filtered out by colour).
        using var stroke = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2 };
        for (var i = 0; i < 4; i++)
        {
            stroke.Color = RandomColor(10, 150);
            using var path = new SKPath();
            path.MoveTo(0, RandomNumberGenerator.GetInt32(15, Height - 15));
            path.CubicTo(
                Width / 3f, RandomNumberGenerator.GetInt32(Height), 2 * Width / 3f, RandomNumberGenerator.GetInt32(Height),
                Width, RandomNumberGenerator.GetInt32(15, Height - 15));
            canvas.DrawPath(path, stroke);
        }

        for (var i = 0; i < 150; i++)
        {
            paint.Color = RandomColor(0, 200);
            canvas.DrawCircle(RandomNumberGenerator.GetInt32(Width), RandomNumberGenerator.GetInt32(Height), 1, paint);
        }

        using var warped = Warp(bitmap);
        using var image = SKImage.FromBitmap(warped);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>Sine wave shift of every column: breaks straight character edges that OCR relies on.</summary>
    private static SKBitmap Warp(SKBitmap source)
    {
        var result = new SKBitmap(Width, Height);
        var amplitude = 3 + RandomNumberGenerator.GetInt32(0, 3);
        var wavelength = 28 + RandomNumberGenerator.GetInt32(0, 14);
        var phase = RandomNumberGenerator.GetInt32(0, 628) / 100.0;
        for (var x = 0; x < Width; x++)
        {
            var shift = (int)Math.Round(amplitude * Math.Sin(2 * Math.PI * x / wavelength + phase));
            for (var y = 0; y < Height; y++)
            {
                var sy = Math.Clamp(y + shift, 0, Height - 1);
                result.SetPixel(x, y, source.GetPixel(x, sy));
            }
        }

        return result;
    }

    private static SKColor RandomColor(int min, int max) => new(
        (byte)RandomNumberGenerator.GetInt32(min, max), (byte)RandomNumberGenerator.GetInt32(min, max), (byte)RandomNumberGenerator.GetInt32(min, max));
}
