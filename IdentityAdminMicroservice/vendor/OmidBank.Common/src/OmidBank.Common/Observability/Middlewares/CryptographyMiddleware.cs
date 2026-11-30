using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Cryptography.Abstraction;
using OmidBank.Common.Models.Cryptography;

namespace OmidBank.Common.Observability.Middlewares;

public class CryptographyMiddleware(
    RequestDelegate next,
    ILogger<CryptographyMiddleware> logger)
{
    public async Task Invoke(HttpContext context, IEncryption encryptionService)
    {
        var encryptAttribute = context.GetEndpoint()?.Metadata.GetMetadata<EncryptAttribute>();
        if (encryptAttribute is null || MiddlewareUtility.IsGrpc(context))
        {
            await next(context);
            return;
        }

        var mediaType = MiddlewareUtility.GetMediaType(context.Request.ContentType);
        var kind = MiddlewareUtility.Classify(mediaType);
        if (kind is HttpBodyKind.Multipart or HttpBodyKind.Binary)
        {
            await next(context);
            return;
        }

        var ct = context.RequestAborted;
        var rawBody = await MiddlewareUtility.ReadRequestBodyAsync(context.Request, ct);
        if (!TryReadEncryptionEnvelope(rawBody, out var encryptedEnvelope))
            throw new Exception();

        try
        {
            var decryptedBody = encryptionService.Decrypt<object>(encryptedEnvelope.EncryptedKey, encryptedEnvelope.EncryptedData);
            var bodyStr = JsonConvert.SerializeObject(decryptedBody.Value);
            var bytes = Encoding.UTF8.GetBytes(bodyStr);
            context.Request.Body = new MemoryStream(bytes);
            context.Request.ContentLength = bytes.Length;
            context.Request.ContentType = "application/json; charset=utf-8";

            var originalResponseBody = context.Response.Body;
            await using var responseBuffer = new MemoryStream();
            context.Response.Body = responseBuffer;
            try
            {
                await next(context);
                var rawResponseBody = await MiddlewareUtility.ReadResponseBodyAsync(context.Response, ct);
                var encryptedResponse = encryptionService.Encrypt(rawResponseBody, decryptedBody.Key, null, encryptedEnvelope.EncryptedData);
                var encryptedBytes = Encoding.UTF8.GetBytes(encryptedResponse);
                context.Response.ContentLength = encryptedBytes.Length;
                await originalResponseBody.WriteAsync(encryptedBytes, ct);
            }
            finally
            {
                context.Response.Body = originalResponseBody;
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not decrypt Request body");
        }
    }

    private static bool TryReadEncryptionEnvelope(string rawBody, out EncryptionDataModel envelope)
    {
        envelope = null!;
        try
        {
            var result = JsonConvert.DeserializeObject<EncryptionDataModel>(rawBody);
            if (result is null || string.IsNullOrWhiteSpace(result.EncryptedKey) || string.IsNullOrWhiteSpace(result.EncryptedData))
                return false;

            envelope = result;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
