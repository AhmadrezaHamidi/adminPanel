namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;

public sealed class PagedResponse<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];

    public int Total { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}
