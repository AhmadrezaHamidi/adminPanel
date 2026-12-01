using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;

namespace OmidBank.AdminPanel.IntegrationTest.Infrastructure;

/// <summary>
/// HTTP client of the API, as the panel uses it: a fixed browser User-Agent and, once signed in, a Bearer token.
/// Bodies go through Newtonsoft, like the host's own formatters.
/// </summary>
public sealed class ApiClient
{
    public const string DefaultUserAgent = "AdminPanel.IntegrationTest/1.0";

    /// <summary>A failed <c>Result&lt;bool&gt;</c> carries <c>"data": null</c>.</summary>
    private static readonly JsonSerializerSettings Json = new() { NullValueHandling = NullValueHandling.Ignore };

    public ApiClient(HttpClient http, string userAgent)
    {
        Http = http;
        Http.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
    }

    public HttpClient Http { get; }

    public string? Token { get; private set; }

    public ApiClient WithToken(string token)
    {
        Token = token;
        Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return this;
    }

    public Task<ApiResponse<T>> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url, null);

    public Task<ApiResponse<T>> PostAsync<T>(string url, object? body = null) => SendAsync<T>(HttpMethod.Post, url, body ?? new { });

    public Task<ApiResponse<T>> PutAsync<T>(string url, object body) => SendAsync<T>(HttpMethod.Put, url, body);

    public async Task<ApiResponse<T>> SendAsync<T>(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
            request.Content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");

        using var response = await Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        var result = text.TrimStart().StartsWith('{') ? JsonConvert.DeserializeObject<ApiResult<T>>(text, Json) : null;
        return new ApiResponse<T>(response.StatusCode, result, response.Headers);
    }
}
