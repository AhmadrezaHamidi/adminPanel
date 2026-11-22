using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using OmidBank.Common.Cache;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Handler.Admin;

/// <summary>
/// ورود دومرحله‌ای پنل با TOTP (RFC 6238، پنتست WSTG-AUTH-06): کد ۶ رقمی، گام ۳۰ ثانیه، HMAC-SHA1
/// (همان پیش‌فرض Google Authenticator / Microsoft Authenticator).
/// راز در دیتابیس با AES-GCM رمز می‌شود؛ کلید از «Totp:EncryptionKey» (Base64 ِ ۳۲ بایت) و نه از دیتابیس.
/// </summary>
public static class PanelTotp
{
    private const int StepSeconds = 30;
    private const int Digits = 6;

    /// <summary>کلیدهای Redis</summary>
    public const string PendingKey = "Admin:TotpPending:{0}";   // بلیت مرحلهٔ دوم ورود
    public const string LastStepKey = "Admin:TotpLastStep:{0}"; // آخرین گام مصرف‌شده (جلوگیری از استفادهٔ دوباره)
    public const string FailKey = "Admin:TotpFail:{0}";         // شمارش کد اشتباه هر کاربر
    public const int MaxFails = 5;                              // بعد از ۵ کد اشتباه، ۱۵ دقیقه قفل

    /// <summary>راز تصادفی ۲۰ بایتی به Base32 (همان چیزی که در اپ Authenticator وارد می‌شود).</summary>
    public static string NewSecret() => Base32Encode(RandomNumberGenerator.GetBytes(20));

    /// <summary>لینک otpauth برای QR (فرانت از همین متن QR می‌سازد).</summary>
    public static string OtpAuthUri(string issuer, string userName, string secret) =>
        $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(userName)}" +
        $"?secret={secret}&issuer={Uri.EscapeDataString(issuer)}&algorithm=SHA1&digits={Digits}&period={StepSeconds}";

    /// <summary>
    /// کد را با گام فعلی و یک گام قبل/بعد (اختلاف ساعت گوشی) مقایسه می‌کند.
    /// گام‌های کوچک‌تر یا مساوی lastUsedStep قبول نمی‌شوند تا یک کد دو بار مصرف نشود.
    /// </summary>
    public static bool Verify(string base32Secret, string? code, long lastUsedStep, out long matchedStep)
    {
        matchedStep = 0;
        code = code?.Trim();
        if (code is null || code.Length != Digits || !code.All(char.IsAsciiDigit))
            return false;

        var key = Base32Decode(base32Secret);
        var now = DateTimeOffset.Now.ToUnixTimeSeconds() / StepSeconds;
        for (var step = now - 1; step <= now + 1; step++)
        {
            if (step <= lastUsedStep) continue;
            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Code(key, step)), Encoding.ASCII.GetBytes(code)))
            {
                matchedStep = step;
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// کد کاربر را با قفل شمارشی (۵ اشتباه ← ۱۵ دقیقه) و ضد تکرار بررسی می‌کند.
    /// null یعنی درست است؛ وگرنه کد و پیام خطا.
    /// </summary>
    public static (EResponseStatusCode Code, string Message)? Check(IRedisCacheManager cache, int panelUserId, string base32Secret, string? code)
    {
        var failKey = string.Format(FailKey, panelUserId);
        var fail = cache.Read<TotpFail>(failKey);
        if (fail != null && DateTime.Now - fail.FirstAt > TimeSpan.FromMinutes(15)) fail = null;
        if (fail != null && fail.Count >= MaxFails)
            return (EResponseStatusCode.TooManyRequests, "کد اشتباه زیاد وارد شد؛ ۱۵ دقیقهٔ دیگر دوباره امتحان کنید.");

        var lastKey = string.Format(LastStepKey, panelUserId);
        var last = cache.Read<TotpLastStep>(lastKey)?.Step ?? 0;
        if (!Verify(base32Secret, code, last, out var step))
        {
            cache.Write(failKey, new TotpFail((fail?.Count ?? 0) + 1, fail?.FirstAt ?? DateTime.Now), ECacheTime.HalfAnHour);
            return (EResponseStatusCode.InvalidOtpCode, "کد تأیید اشتباه است.");
        }

        cache.Remove(failKey);
        cache.Write(lastKey, new TotpLastStep(step), ECacheTime.ThreeMinutes);
        return null;
    }

    private static string Code(byte[] key, long step)
    {
        var counter = BitConverter.GetBytes(step);
        if (BitConverter.IsLittleEndian) Array.Reverse(counter);
        var hash = HMACSHA1.HashData(key, counter);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (binary % 1_000_000).ToString("D6");
    }

    // ── رمز کردن راز ────────────────────────────────────────────────────────

    /// <summary>کلید AES از تنظیمات؛ نبودن یا نامعتبر بودن ← null (TOTP کار نمی‌کند، fail-closed).</summary>
    public static byte[]? Key(IConfiguration configuration)
    {
        try
        {
            var key = Convert.FromBase64String(configuration["Totp:EncryptionKey"] ?? "");
            return key.Length == 32 ? key : null;
        }
        catch (FormatException) { return null; }
    }

    public static string Encrypt(byte[] key, string secret)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var plain = Encoding.UTF8.GetBytes(secret);
        var cipher = new byte[plain.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(key, 16);
        aes.Encrypt(nonce, plain, cipher, tag);
        return Convert.ToBase64String([.. nonce, .. tag, .. cipher]);
    }

    public static string Decrypt(byte[] key, string encrypted)
    {
        var data = Convert.FromBase64String(encrypted);
        var cipher = data[28..];
        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(data[..12], cipher, data[12..28], plain);
        return Encoding.UTF8.GetString(plain);
    }

    // ── Base32 (RFC 4648، بدون =) ───────────────────────────────────────────
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    private static string Base32Encode(byte[] data)
    {
        var sb = new StringBuilder();
        int buffer = 0, bits = 0;
        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                sb.Append(Alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }
        if (bits > 0) sb.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        return sb.ToString();
    }

    private static byte[] Base32Decode(string text)
    {
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var c in text.TrimEnd('=').ToUpperInvariant())
        {
            var value = Alphabet.IndexOf(c);
            if (value < 0) throw new FormatException("Invalid Base32");
            buffer = (buffer << 5) | value;
            bits += 5;
            if (bits >= 8)
            {
                bytes.Add((byte)(buffer >> (bits - 8)));
                bits -= 8;
            }
        }
        return [.. bytes];
    }
}

/// <summary>بلیت مرحلهٔ دوم ورود در Redis (فقط نام کاربری؛ رمز یا راز نگه داشته نمی‌شود).</summary>
public sealed record TotpPending(int PanelUserId, string UserName, DateTime ExpiresAt);

public sealed record TotpFail(int Count, DateTime FirstAt);

public sealed record TotpLastStep(long Step);
