using MediatR;

namespace OmidBank.Common
{
    public static class Enums
    {
        public enum EResponseStatusCode { DoneSuccessfully, InvalidPassword, BadRequest, Unauthorized, Failed, ItemIsNotFound, WrongParameters, InternalServerError }
        public enum ECacheTime { FiveMinutes, OneHour, OneDay }
    }
    public static class JsonHelper
    {
        public static System.Text.Json.JsonSerializerOptions JsonCamelCaseOption() => new(System.Text.Json.JsonSerializerDefaults.Web);
    }
}

namespace OmidBank.Common.Base.Shared
{
    public class BaseMessageResponse<T>
    {
        public bool IsSuccess { get; set; }
        public OmidBank.Common.Enums.EResponseStatusCode StatusCode { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }
    }
    public static class MessageResponse
    {
        public static BaseMessageResponse<T> GenerateMessageResponse<T>(OmidBank.Common.Enums.EResponseStatusCode code, T data = default) =>
            new() { StatusCode = code, IsSuccess = code == OmidBank.Common.Enums.EResponseStatusCode.DoneSuccessfully, Data = data, Message = code.ToString() };
        public static BaseMessageResponse<object> GenerateMessageResponse(OmidBank.Common.Enums.EResponseStatusCode code) => GenerateMessageResponse<object>(code);
    }
}

namespace OmidBank.Common.Interface
{
    public class RequestInfo { public string Token { get; set; } public string DeviceInfo { get; set; } public string Version { get; set; } }
    public abstract record BaseQuery<TResponse> : IRequest<TResponse>
    {
        [System.Text.Json.Serialization.JsonIgnore] public RequestInfo RequestInfo { get; set; } = new();
    }
    public interface IBaseHandler<TRequest, TResponse> : IRequestHandler<TRequest, TResponse> where TRequest : IRequest<TResponse> { }
}

namespace OmidBank.Common.Cache
{
    public interface IRedisCacheManager
    {
        string Read(string key);
        void Write(string key, string value, OmidBank.Common.Enums.ECacheTime time);
        void Remove(string key);
    }
    public static class CacheKey
    {
        public const string AdminCaptcha = "admin:captcha:{0}";
        public const string TosanUserSessionId = "tosan:session:{0}";
    }
}

namespace OmidBank.Common.Cookie { public static class CookieKey { public const string Token = "token"; } }
namespace OmidBank.Common.Cryptography { public static class Placeholder { } }

namespace OmidBank.Common.JwtHelper
{
    public class TokenClaims { public object UserId { get; set; } }
    public interface IJwtService
    {
        string GenerateAsync(int id, string userName, string roleIds, string roleTitles, string menus);
        (bool, string, TokenClaims) ValidateToken(string token);
    }
}

namespace OmidBank.Common.Helper.Hashing
{
    /// <summary>
    /// جایگزین توسعهٔ پکیج واقعی OmidBank (در Nexus). رمز با PBKDF2-HMAC-SHA256 و نمک تصادفی ذخیره می‌شود:
    /// PBKDF2$تکرار$نمک(base64)$هش(base64). فقط توسعه؛ در محیط واقعی پکیج Nexus جایگزین می‌شود.
    /// </summary>
    public static class Cryptography
    {
        private const string Prefix = "PBKDF2";
        private const int Iterations = 100_000;
        private const int SaltSize = 16, HashSize = 32;
        private const string LegacyPrefix = "H:";

        public static string Hash(string value)
        {
            var salt = System.Security.Cryptography.RandomNumberGenerator.GetBytes(SaltSize);
            var hash = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(value, salt, Iterations, System.Security.Cryptography.HashAlgorithmName.SHA256, HashSize);
            return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool Verify(string value, string hash)
        {
            if (value is null || hash is null) return false;

            // IdentityDev قدیمی هنوز «H:»+رمز دارد؛ هنگام شروع Admin.Api در Development به PBKDF2 ارتقا می‌یابد (IsLegacy/LegacyPlain).
            if (IsLegacy(hash))
                return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                    System.Text.Encoding.UTF8.GetBytes(hash), System.Text.Encoding.UTF8.GetBytes(LegacyPrefix + value));

            var parts = hash.Split('$');
            if (parts.Length != 4 || parts[0] != Prefix || !int.TryParse(parts[1], out var iterations) || iterations < 1) return false;
            try
            {
                var salt = Convert.FromBase64String(parts[2]);
                var expected = Convert.FromBase64String(parts[3]);
                var actual = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(value, salt, iterations, System.Security.Cryptography.HashAlgorithmName.SHA256, expected.Length);
                return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException) { return false; }
        }

        /// <summary>هش قدیمی «H:»+رمز (متن خوانا) که باید ارتقا یابد.</summary>
        public static bool IsLegacy(string hash) => hash is not null && hash.StartsWith(LegacyPrefix, StringComparison.Ordinal);

        /// <summary>رمز خوانای یک هش قدیمی را برمی‌گرداند تا با PBKDF2 دوباره هش شود (فقط ارتقای دیتابیس توسعه).</summary>
        public static string LegacyPlain(string hash) => hash[LegacyPrefix.Length..];
    }
}

namespace IdentityService.Contracts.Transaction
{
    public interface IUnitOfWork { Task<int> SaveChangesAsync(CancellationToken cancellationToken); }
}
