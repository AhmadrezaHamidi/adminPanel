using OmidBank.Common.Requests;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Request;

public record PagedRequest : BaseRequest
{
    public const int MaxPageSize = 200;

    /// <summary>Search text (name, user name, ...).</summary>
    public string? Term { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
