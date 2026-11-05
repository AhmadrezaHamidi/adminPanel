using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Admin.Api.DevIdentity;

/// <summary>
/// JWT امضاشدهٔ توسعه (HS256) برای Identity جعلی: sub = نام کاربری، iat، exp.
/// فقط وقتی Identity:Mock روشن است (و Production نیست) استفاده می‌شود؛ جای توکن واقعی Identity را نمی‌گیرد.
/// </summary>
public static class DevJwt
{
    public const string Issuer = "facility-dev-identity";

    public static string Create(string secret, string userName, DateTimeOffset now, TimeSpan lifetime)
    {
        var header = Base64Url(Encoding.UTF8.GetBytes("{\"alg\":\"HS256\",\"typ\":\"JWT\"}"));
        var payload = Base64Url(JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object>
        {
            ["iss"] = Issuer,
            ["sub"] = userName,
            ["iat"] = now.ToUnixTimeSeconds(),
            ["exp"] = now.Add(lifetime).ToUnixTimeSeconds(),
        }));
        return $"{header}.{payload}.{Sign(secret, $"{header}.{payload}")}";
    }

    /// <summary>نام کاربری داخل توکن؛ null اگر امضا، قالب، صادرکننده یا زمان انقضا درست نباشد.</summary>
    public static string? ReadUserName(string secret, string token, DateTimeOffset now)
    {
        var parts = token.Split('.');
        if (parts.Length != 3) return null;
        var expected = Encoding.ASCII.GetBytes(Sign(secret, $"{parts[0]}.{parts[1]}"));
        if (!CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(parts[2]))) return null;
        try
        {
            using var doc = JsonDocument.Parse(FromBase64Url(parts[1]));
            var root = doc.RootElement;
            if (root.GetProperty("iss").GetString() != Issuer) return null;
            if (root.GetProperty("exp").GetInt64() <= now.ToUnixTimeSeconds()) return null;
            return root.GetProperty("sub").GetString();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    private static string Sign(string secret, string data)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Base64Url(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
    }

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] FromBase64Url(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
    }
}
