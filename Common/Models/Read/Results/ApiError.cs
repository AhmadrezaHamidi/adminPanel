namespace OmidBank.Common.Models.Read.Results;

public record ApiError(
    EErrorCategory Category,
    string Code, 
    string Message, 
    IEnumerable<ValidationError>? ValidationErrors = null
);