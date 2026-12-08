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
    private const int Width = 200;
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
        canvas.Clear(SKColors.White);

        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        using var font = new SKFont { Size = 40, Typeface = CaptchaFont.Typeface };
        for (var i = 0; i < text.Length; i++)
        {
            canvas.Save();
            var x = 20 + i * 32;
            canvas.RotateDegrees(RandomNumberGenerator.GetInt32(-15, 16), x, 50);
            canvas.DrawText(text[i].ToString(), x, 55 + RandomNumberGenerator.GetInt32(-6, 7), font, paint);
            canvas.Restore();
        }

        for (var i = 0; i < 6; i++)
            canvas.DrawLine(
                RandomNumberGenerator.GetInt32(Width), RandomNumberGenerator.GetInt32(Height),
                RandomNumberGenerator.GetInt32(Width), RandomNumberGenerator.GetInt32(Height), paint);

        for (var i = 0; i < 60; i++)
            canvas.DrawCircle(RandomNumberGenerator.GetInt32(Width), RandomNumberGenerator.GetInt32(Height), 1, paint);

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
