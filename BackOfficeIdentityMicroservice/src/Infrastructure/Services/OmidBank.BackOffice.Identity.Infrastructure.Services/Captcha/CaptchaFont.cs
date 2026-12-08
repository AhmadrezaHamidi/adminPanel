using SkiaSharp;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Captcha;

/// <summary>
/// The captcha's font, embedded in this assembly (Captcha/Fonts/DejaVuSans-Bold.ttf, license next to it), so the
/// image does not depend on fonts installed on the server. The aspnet Docker image has none, and
/// <see cref="SKTypeface.Default"/> there draws no digits at all: the captcha came out as lines and dots only.
/// </summary>
internal static class CaptchaFont
{
    internal const string ResourceName = "OmidBank.BackOffice.Identity.Infrastructure.Services.Captcha.Fonts.DejaVuSans-Bold.ttf";

    private static readonly Lazy<SKTypeface> Instance = new(Load);

    public static SKTypeface Typeface => Instance.Value;

    private static SKTypeface Load()
    {
        using var stream = typeof(CaptchaFont).Assembly.GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException($"Embedded captcha font '{ResourceName}' is missing.");
        using var data = SKData.Create(stream);
        return SKTypeface.FromData(data)
               ?? throw new InvalidOperationException($"Embedded captcha font '{ResourceName}' could not be read.");
    }
}
