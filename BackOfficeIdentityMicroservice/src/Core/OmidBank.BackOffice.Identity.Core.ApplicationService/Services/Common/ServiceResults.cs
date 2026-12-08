using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;

/// <summary>The facades' failure shapes, so every feature maps a domain error the same way.</summary>
internal static class ServiceResults
{
    public static Result<T> Success<T>(T data) => Result<T>.Success(data);

    public static Result<T> Failure<T>(EErrorCategory category, string code, string message) =>
        Result<T>.Failure(category, code, message);

    public static Result<T> NotFound<T>(string code, string message) =>
        Failure<T>(EErrorCategory.NotFound, code, message);

    public static Result<T> Duplicated<T>(string code, string message) =>
        Failure<T>(EErrorCategory.Validation, code, message);

    public static Result<T> Unauthorized<T>(string? message = null) =>
        Failure<T>(EErrorCategory.Unauthorized, BackOfficeIdentityErrorCodes.Unauthorized,
            message ?? BackOfficeIdentityErrorMessages.Unauthorized);

    /// <summary>Invalid input → RequestInvalid; a broken rule → <c>{Feature}-Rejected</c>.</summary>
    public static Result<T> Failed<T>(BusinessException exception, string rejectedCode) =>
        exception.Kind == EBusinessErrorKind.Invalid
            ? Failure<T>(EErrorCategory.Validation, BackOfficeIdentityErrorCodes.RequestInvalid, exception.Message)
            : Failure<T>(EErrorCategory.Business, rejectedCode, exception.Message);

    public static Result<T> Conflict<T>() =>
        Failure<T>(EErrorCategory.Business, BackOfficeIdentityErrorCodes.ConcurrencyConflict,
            BackOfficeIdentityErrorMessages.ConcurrencyConflict);
}
