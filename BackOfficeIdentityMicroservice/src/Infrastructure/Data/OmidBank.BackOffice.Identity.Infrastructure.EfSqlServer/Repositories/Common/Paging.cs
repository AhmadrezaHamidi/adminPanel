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
            // QA PAG-*-5: a page past int.MaxValue rows is simply empty (the old (page - 1) * size overflowed: 500).
            Items = await query.Skip(SkipOf(page, size)).Take(size).ToListAsync(ct),
            Page = page,
            PageSize = size
        };
    }

    /// <summary>Rows to skip for <paramref name="page"/>; past int.MaxValue it stays int.MaxValue (an empty page).</summary>
    public static int SkipOf(int page, int size) => (int)Math.Min((long)(Math.Max(page, 1) - 1) * size, int.MaxValue);

    /// <summary><c>null</c> for no search text; otherwise the trimmed text for a LIKE.</summary>
    public static string? Term(this PagedRequest request) =>
        string.IsNullOrWhiteSpace(request.Term) ? null : request.Term.Trim();
}
