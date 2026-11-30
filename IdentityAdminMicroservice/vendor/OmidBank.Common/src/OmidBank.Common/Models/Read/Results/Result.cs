namespace OmidBank.Common.Models.Read.Results;

public class Result<TData>
{
    public bool IsSuccess { get; init; }
    public TData? Data { get; init; }
    public int StatusCode { get; init; } = 1;
    public ApiError? Error { get; init; }
    public DateTime TimestampUtc { get; init; } = TimeProvider.System.GetLocalNow().DateTime;

    // Factory Methods برای سهولت و جلوگیری از new کردن دستی
    public static Result<TData> Success(TData data) => new() { IsSuccess = true, Data = data };

    public static Result<TData> Failure(EErrorCategory category, string errorCode, string message, IEnumerable<ValidationError>? validationErrors = null) =>
        new()
        {
            IsSuccess = false,
            Error = new ApiError(category, errorCode, message, validationErrors)
        };
    
    public static Result<TData> UnAuthorize() =>
        new()
        {
            IsSuccess = false,
            StatusCode = 220,
            Error = new ApiError(EErrorCategory.Unauthorized, "UnAuthorized", "عدم دسترسی")
        };
}