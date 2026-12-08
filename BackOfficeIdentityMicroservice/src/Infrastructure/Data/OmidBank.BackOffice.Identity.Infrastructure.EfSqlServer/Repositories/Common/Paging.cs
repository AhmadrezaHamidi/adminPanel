using Microsoft.EntityFrameworkCore;
using OmidBank.Common.Models.Read.Results;
using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.Common;

internal static class Paging
{
    public static async Task<PagedResponse<T>> ToPageAsync<T>(this IQueryable<T> query, PagedRequest request, CancellationToken ct)
    {
        var page = request.Page <= 0 ? 1 : request.Page;
        var size = request.PageSize is <= 0 or > PagedRequest.MaxPageSize ? 20 : request.PageSize;
        return new PagedResponse<T>
        {
            Total = await query.CountAsync(ct),
            Items = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct),
            Page = page,
            PageSize = size
        };
    }

    /// <summary><c>null</c> for no search text; otherwise the trimmed text for a LIKE.</summary>
    public static string? Term(this PagedRequest request) =>
        string.IsNullOrWhiteSpace(request.Term) ? null : request.Term.Trim();
}
