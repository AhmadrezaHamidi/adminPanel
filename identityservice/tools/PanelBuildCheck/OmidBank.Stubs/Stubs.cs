using MediatR;

namespace OmidBank.Common
{
    public static class Enums
    {
        public enum EResponseStatusCode { DoneSuccessfully, InvalidPassword, BadRequest, Unauthorized, Failed, ItemIsNotFound, WrongParameters, InternalServerError, NotFound, DuplicateKey }
        // نام‌های enum واقعی پروژه (AnHour و ...) + OneHour نسخهٔ قدیمی stub
        public enum ECacheTime { OneMinutes, TwoMinutes, ThreeMinutes, FiveMinutes, OneQuarter, HalfAnHour, AnHour, OneHour, OneDay, OneWeek }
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
    public class RequestInfo { public string Token { get; set; } public string DeviceInfo { get; set; } public string Version { get; set; } public string IP { get; set; } }
    public abstract record BaseQuery<TResponse> : IRequest<TResponse>
    {
        [System.Text.Json.Serialization.JsonIgnore] public RequestInfo RequestInfo { get; set; } = new();
    }
    public abstract record BaseCommand<TResponse> : IRequest<TResponse>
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
    public static class Cryptography
    {
        public static string Hash(string value) => "H:" + value;
        public static bool Verify(string value, string hash) => hash == "H:" + value;
    }
}

namespace IdentityService.Contracts.Transaction
{
    public interface IUnitOfWork { Task<int> SaveChangesAsync(CancellationToken cancellationToken); }
}
