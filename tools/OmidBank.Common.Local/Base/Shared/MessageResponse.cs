using static OmidBank.Common.Enums;

namespace OmidBank.Common.Base.Shared;

public static class MessageResponse
{
    public static BaseMessageResponse<T> GenerateMessageResponse<T>(EResponseStatusCode statusCode, T data = default) =>
        new()
        {
            IsSuccess = statusCode == EResponseStatusCode.DoneSuccessfully,
            StatusCode = statusCode,
            Message = statusCode.ToString(),
            Data = data,
        };

    /// <summary>Overload of the real package used by Facility: HTTP-style int code + data + message.</summary>
    public static BaseMessageResponse<T> GenerateMessageResponse<T>(int statusCode, T data, string message) =>
        new()
        {
            IsSuccess = statusCode is >= 200 and < 300,
            StatusCode = (EResponseStatusCode)statusCode,
            Message = message,
            Data = data,
        };

    /// <summary>HTTP status for a response code: the built-in codes are HTTP codes, the others map by their first 3 digits.</summary>
    public static int ToHttpStatus(EResponseStatusCode statusCode)
    {
        var code = (int)statusCode;
        while (code >= 1000) code /= 10;
        return code is >= 200 and < 600 ? code : 500;
    }
}
