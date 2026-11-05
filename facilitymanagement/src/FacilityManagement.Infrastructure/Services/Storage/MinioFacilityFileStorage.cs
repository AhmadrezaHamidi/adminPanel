using FacilityManagement.Contracts.Services.Storage;
using Minio;
using Minio.DataModel.Args;
using Minio.Exceptions;

namespace FacilityManagement.Infrastructure.Services.Storage;

/// <summary>
/// محتوای فایل‌های پنل در Minio. کلید: facility-panel/[folder/]yyyy/MM/{guid}{ext}؛ نام اصلی و نوع فایل در جدول panel.Files است.
/// دانلود با لینک موقت (presigned GET) انجام می‌شود و فایل از سرویس عبور نمی‌کند.
///
/// presign: امضای لینک به آدرس (host) وابسته است. اگر Minio از داخل شبکه با آدرسی مثل minio:9000 در دسترس است ولی مرورگر
/// آن را با آدرس دیگری می‌بیند، کلاینت دوم با FacilityPanel:Minio:PublicEndpoint ساخته و فقط برای امضا استفاده می‌شود
/// (امضا به شبکه نیاز ندارد).
/// </summary>
public sealed class MinioFacilityFileStorage : IFacilityFileStorage
{
    public const string Prefix = "facility-panel";

    private readonly IMinioClient minio;
    private readonly string bucket;
    private readonly IMinioClient _presign;
    private readonly SemaphoreSlim _bucketLock = new SemaphoreSlim(1, 1);
    private bool _bucketReady;

    /// <param name="presignClient">کلاینت جدا با آدرس عمومی، فقط برای امضای لینک (اختیاری).</param>
    public MinioFacilityFileStorage(IMinioClient minio, string bucket, IMinioClient? presignClient = null)
    {
        this.minio = minio;
        this.bucket = bucket;
        _presign = presignClient ?? minio;
    }

    public async Task<string> PutAsync(string fileName, string contentType, Stream content, long size, CancellationToken ct, string? folder = null)
    {
        await EnsureBucketAsync(ct);
        var folderPart = string.IsNullOrWhiteSpace(folder) ? "" : folder.Trim('/') + "/";
        var key = $"{Prefix}/{folderPart}{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid():N}{Path.GetExtension(fileName).ToLowerInvariant()}";
        await minio.PutObjectAsync(new PutObjectArgs()
            .WithBucket(bucket).WithObject(key).WithStreamData(content).WithObjectSize(size)
            .WithContentType(string.IsNullOrEmpty(contentType) ? "application/octet-stream" : contentType), ct);
        return key;
    }

    public async Task<string?> GetDownloadUrlAsync(string storageKey, string fileName, string contentType, TimeSpan expiry, CancellationToken ct)
    {
        if (!IsOwnKey(storageKey)) return null;
        try
        {
            await minio.StatObjectAsync(new StatObjectArgs().WithBucket(bucket).WithObject(storageKey), ct);
        }
        catch (ObjectNotFoundException)
        {
            return null;
        }

        // نام فارسی فایل در هدر دانلود (RFC 5987) و نوع فایل؛ Minio این دو را به پاسخ GET اضافه می‌کند.
        var headers = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["response-content-disposition"] = ContentDisposition(fileName),
            ["response-content-type"] = string.IsNullOrEmpty(contentType) ? "application/octet-stream" : contentType,
        };
        return await _presign.PresignedGetObjectAsync(new PresignedGetObjectArgs()
            .WithBucket(bucket).WithObject(storageKey).WithExpiry((int)Math.Clamp(expiry.TotalSeconds, 1, 7 * 24 * 3600))
            .WithHeaders(headers));
    }

    public async Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct)
    {
        if (!IsOwnKey(storageKey)) return null;
        try
        {
            var buffer = new MemoryStream();
            await minio.GetObjectAsync(new GetObjectArgs().WithBucket(bucket).WithObject(storageKey)
                .WithCallbackStream((s, token) => s.CopyToAsync(buffer, token)), ct);
            buffer.Position = 0;
            return buffer;
        }
        catch (ObjectNotFoundException)
        {
            return null;
        }
    }

    internal static string ContentDisposition(string fileName)
    {
        var name = Path.GetFileName(fileName);
        var ascii = new string(name.Select(ch => ch is >= ' ' and < (char)127 and not '"' and not '\\' ? ch : '_').ToArray());
        return $"attachment; filename=\"{ascii}\"; filename*=UTF-8''{Uri.EscapeDataString(name)}";
    }

    private static bool IsOwnKey(string storageKey) =>
        storageKey.StartsWith(Prefix + "/", StringComparison.Ordinal) && !storageKey.Contains("..", StringComparison.Ordinal);

    private async Task EnsureBucketAsync(CancellationToken ct)
    {
        if (_bucketReady) return;
        await _bucketLock.WaitAsync(ct);
        try
        {
            if (!await minio.BucketExistsAsync(new BucketExistsArgs().WithBucket(bucket), ct))
                await minio.MakeBucketAsync(new MakeBucketArgs().WithBucket(bucket), ct);
            _bucketReady = true;
        }
        finally
        {
            _bucketLock.Release();
        }
    }
}
