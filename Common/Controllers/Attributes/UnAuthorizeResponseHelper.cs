using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Newtonsoft.Json;
using OmidBank.Common.Cache.Abstraction;
using OmidBank.Common.Cache.Constants;
using OmidBank.Common.Cryptography.Abstraction;
using OmidBank.Common.Models.Cryptography;
using OmidBank.Common.Requests;

namespace OmidBank.Common.Controllers.Attributes;

public class UnAuthorizeResponseHelper(ICacheService cacheService, IEncryption encryption)
{
    public async Task SendAsync(ActionExecutingContext context, object responseBody, RequestInfo requestInfo, CancellationToken ct)
    {
        var checkEncrypt = context.ActionArguments is not null && context.ActionArguments.Any(a => a.Value.GetType() == typeof(EncryptionDataModel));
        if (checkEncrypt)
        {
            var encryptKey = ((EncryptionDataModel)(dynamic)context.ActionArguments.FirstOrDefault().Value).EncryptedKey;
            var encryptData = ((EncryptionDataModel)(dynamic)context.ActionArguments.FirstOrDefault().Value).EncryptedData;

            var requestResult = encryption.Decrypt<object>(encryptData, encryptKey, requestInfo);

            var response = encryption.Encrypt(JsonConvert.SerializeObject(responseBody), requestResult.Key, requestInfo, encryptData);
            await context.HttpContext.Response.WriteAsync(response, ct);

            await cacheService.RemoveAsync(string.Format(CacheKey.TosanUserSessionId, requestInfo.Token));
            return;
        }

        await cacheService.RemoveAsync(string.Format(CacheKey.TosanUserSessionId, requestInfo.Token));
        var plainResponse = JsonConvert.SerializeObject(responseBody);
        await context.HttpContext.Response.WriteAsync(plainResponse, ct);
    }
}
