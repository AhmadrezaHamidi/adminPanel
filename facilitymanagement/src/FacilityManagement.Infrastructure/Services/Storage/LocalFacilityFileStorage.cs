using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FacilityManagement.Contracts.Services.Storage;

namespace FacilityManagement.Infrastructure.Services.Storage;

/// <summary>
/// فقط توسعه: محتوای فایل روی دیسک. ⚠ محیط واقعی Minio است (FacilityPanel:Minio:Endpoint).
/// برای اینکه رفتار دانلود مثل Minio باشد، این‌جا هم لینک موقت امضاشده ساخته می‌شود و LocalFilesController
/// آن را سرو می‌کند: {baseUrl}Files/Local?key=..&amp;name=..&amp;type=..&amp;exp=..&amp;sig=..
/// </summary>
public sealed class LocalFacilityFileStorage : IFacilityFileStorage
{
    private readonly string _root;
    private readonly string _baseUrl;
    private readonly byte[] _secret;

    /// <param name="baseUrl">آدرس عمومی سرویس Facility با / پایانی (FacilityPanel:PublicBaseUrl)؛ خالی یعنی لینک نسبی.</param>
    /// <param name="secret">کلید امضا؛ null یعنی کلید تصادفی (لینک‌ها با ری‌استارت باطل می‌شوند).</param>
    public LocalFacilityFileStorage(string root, string? baseUrl = null, string? secret = null)
    {
        _root = Path.GetFullPath(root);
        _baseUrl = string.IsNullOrWhiteSpace(baseUrl) ? "" : baseUrl.TrimEnd('/') + "/";
        _secret = string.IsNullOrEmpty(secret) ? RandomNumberGenerator.GetBytes(32) : Encoding.UTF8.GetBytes(secret);
    }

    public async Task<string> PutAsync(string fileName, string contentType, Stream content, long size, CancellationToken ct, string? folder = null)
    {
        var folderPart = string.IsNullOrWhiteSpace(folder) ? "" : folder.Trim('/') + "/";
        var key = $"{folderPart}{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid():N}{Path.GetExtension(fileName).ToLowerInvariant()}";
        var path = Path.Combine(_root, key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = File.Create(path);
        await content.CopyToAsync(file, ct);
        return key;
    }

    public Task<string?> GetDownloadUrlAsync(string storageKey, string fileName, string contentType, TimeSpan expiry, CancellationToken ct)
    {
        if (PathOf(storageKey) is not { } path || !File.Exists(path)) return Task.FromResult<string?>(null);
        var exp = DateTimeOffset.UtcNow.Add(expiry).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var type = string.IsNullOrEmpty(contentType) ? "application/octet-stream" : contentType;
        var name = Path.GetFileName(fileName);
        var url = $"{_baseUrl}Files/Local?key={Uri.EscapeDataString(storageKey)}&name={Uri.EscapeDataString(name)}" +
                  $"&type={Uri.EscapeDataString(type)}&exp={exp}&sig={Sign(storageKey, name, type, exp)}";
        return Task.FromResult<string?>(url);
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct) =>
        Task.FromResult<Stream?>(PathOf(storageKey) is { } path && File.Exists(path) ? File.OpenRead(path) : null);

    /// <summary>برای LocalFilesController: مسیر فایل اگر امضا معتبر و منقضی‌نشده باشد.</summary>
    public string? ResolveSigned(string key, string name, string type, string exp, string sig)
    {
        if (!long.TryParse(exp, NumberStyles.None, CultureInfo.InvariantCulture, out var unix)
            || DateTimeOffset.FromUnixTimeSeconds(unix) < DateTimeOffset.UtcNow) return null;
        var expected = Encoding.ASCII.GetBytes(Sign(key, name, type, exp));
        if (!CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(sig ?? ""))) return null;
        return PathOf(key) is { } path && File.Exists(path) ? path : null;
    }

    private string Sign(string key, string name, string type, string exp) =>
        Convert.ToHexString(HMACSHA256.HashData(_secret, Encoding.UTF8.GetBytes($"{key}\n{name}\n{type}\n{exp}"))).ToLowerInvariant();

    private string? PathOf(string storageKey)
    {
        var path = Path.GetFullPath(Path.Combine(_root, storageKey));
        return path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? path : null;
    }
}
