using OmidBank.Common.Models.Read.Results;

namespace OmidBank.AdminPanel.IntegrationTest.Infrastructure;

/// <summary>The JSON of Common's <c>Result&lt;T&gt;</c>, as a client reads it.</summary>
public sealed class ApiResult<T>
{
    public bool IsSuccess { get; set; }
    public T? Data { get; set; }
    public ApiError? Error { get; set; }
}

public sealed class ApiError
{
    public EErrorCategory Category { get; set; }
    public string? Code { get; set; }
    public string? Message { get; set; }
}
