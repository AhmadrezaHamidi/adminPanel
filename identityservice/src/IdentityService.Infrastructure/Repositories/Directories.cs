using System.Net.Http.Json;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using Microsoft.Extensions.Logging;

namespace IdentityService.Infrastructure.Repositories;

/// <summary>⚠ تصمیم D6: تا منبع شعب مشخص شود، فهرست خالی برمی‌گرداند (فرم کد شعبه را دستی می‌گیرد).</summary>
public sealed class NotConfiguredBranchDirectory : IBranchDirectory
{
    public Task<IReadOnlyList<LookupItemDto>> SearchAsync(string? term, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LookupItemDto>>([]);
}

/// <summary>
/// فهرست شرکت‌ها از Facility: GET Internal/Companies/Lookup?term=
/// HttpClient نام‌دار «Facility» با BaseAddress و هدر کلید داخلی در DI تنظیم می‌شود.
/// اگر Facility در دسترس نباشد، فهرست خالی برمی‌گرداند (فرم کاربر از کار نمی‌افتد).
/// </summary>
public sealed class FacilityCompanyDirectory(IHttpClientFactory httpClientFactory, ILogger<FacilityCompanyDirectory> logger) : ICompanyDirectory
{
    public const string HttpClientName = "Facility";

    public async Task<IReadOnlyList<LookupItemDto>> SearchAsync(string? term, CancellationToken cancellationToken)
    {
        try
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            var url = "Internal/Companies/Lookup" + (string.IsNullOrWhiteSpace(term) ? "" : "?term=" + Uri.EscapeDataString(term.Trim()));
            var items = await client.GetFromJsonAsync<List<LookupItemDto>>(url, cancellationToken);
            return items ?? [];
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            logger.LogWarning(ex, "Facility company lookup failed");
            return [];
        }
    }
}
