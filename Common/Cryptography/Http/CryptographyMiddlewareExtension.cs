using Microsoft.AspNetCore.Builder;

namespace OmidBank.Common.Cryptography.Http;

public static class CryptographyMiddlewareExtension
{
    public static IApplicationBuilder UseCryptographyMiddleware(this IApplicationBuilder builder) =>
        builder.UseMiddleware<CryptographyMiddleware>();
}
