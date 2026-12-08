using System.Text;
using Newtonsoft.Json;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.Common.Helper.Http;

public class HttpHelper(HttpClient httpClient, IHttpClientFactory? clientFactory = null) : IHttpHelper
{
    public Task<Result<TResponse>> GetAsync<TResponse>(string url, Dictionary<string, string>? headers, CancellationToken ct) =>
        SendInternalAsync<TResponse>(HttpMethod.Get, url, headers, content: null, ct);

    public Task<Result<TResponse>> PostAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct) =>
        SendInternalAsync<TResponse>(HttpMethod.Post, url, headers, ToJsonContent(request), ct);

    public Task<Result<TResponse>> PutAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct) =>
        SendInternalAsync<TResponse>(HttpMethod.Put, url, headers, ToJsonContent(request), ct);

    public Task<Result<TResponse>> PatchAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct) =>
        SendInternalAsync<TResponse>(HttpMethod.Patch, url, headers, ToJsonContent(request), ct);

    public Task<Result<TResponse>> DeleteAsync<TResponse>(string url, Dictionary<string, string>? headers, CancellationToken ct) =>
        SendInternalAsync<TResponse>(HttpMethod.Delete, url, headers, content: null, ct);

    public Task<Result<TResponse>> DeleteAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct) =>
        SendInternalAsync<TResponse>(HttpMethod.Delete, url, headers, ToJsonContent(request), ct);

    public Task<TResponse> GetExternalAsync<TResponse>(string url, Dictionary<string, string>? headers, CancellationToken ct) =>
        SendExternalAsync<TResponse>(HttpMethod.Get, url, headers, content: null, ct);

    public Task<TResponse> PostExternalAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct) =>
        SendExternalAsync<TResponse>(HttpMethod.Post, url, headers, ToJsonContent(request), ct);

    public Task<TResponse> PutExternalAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct) =>
        SendExternalAsync<TResponse>(HttpMethod.Put, url, headers, ToJsonContent(request), ct);

    public Task<TResponse> PatchExternalAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct) =>
        SendExternalAsync<TResponse>(HttpMethod.Patch, url, headers, ToJsonContent(request), ct);

    public Task<TResponse> DeleteExternalAsync<TResponse>(string url, Dictionary<string, string>? headers, CancellationToken ct) =>
        SendExternalAsync<TResponse>(HttpMethod.Delete, url, headers, content: null, ct);

    public Task<TResponse> DeleteExternalAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct) =>
        SendExternalAsync<TResponse>(HttpMethod.Delete, url, headers, ToJsonContent(request), ct);

    public async Task<ExternalHttpResult> SendExternalAsync(
        HttpMethod method,
        string url,
        Dictionary<string, string>? headers,
        HttpContent? content,
        CancellationToken ct,
        string? clientName = null)
    {
        using var response = await SendCoreAsync(Client(clientName), method, url, headers, content, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        var responseHeaders = response.Headers
            .Concat(response.Content.Headers)
            .GroupBy(header => header.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)group.SelectMany(header => header.Value).ToList(),
                StringComparer.OrdinalIgnoreCase);

        return new ExternalHttpResult((int)response.StatusCode, body, responseHeaders);
    }

    private HttpClient Client(string? clientName)
    {
        if (string.IsNullOrWhiteSpace(clientName))
            return httpClient;

        if (clientFactory is null)
            throw new InvalidOperationException("A named HTTP client was requested, but no client factory is available.");

        return clientFactory.CreateClient(clientName);
    }

    private async Task<Result<TResponse>> SendInternalAsync<TResponse>(
        HttpMethod method,
        string url,
        Dictionary<string, string>? headers,
        HttpContent? content,
        CancellationToken ct)
    {
        try
        {
            using var response = await SendCoreAsync(httpClient, method, url, headers, content, ct);
            var body = await response.Content.ReadAsStringAsync(ct);

            if (string.IsNullOrWhiteSpace(body))
                return Result<TResponse>.Failure(EErrorCategory.ExternalService, "EmptyResponse", "پاسخ خالی از سرویس داخلی");

            var result = JsonConvert.DeserializeObject<Result<TResponse>>(body);
            if (result is null)
                return Result<TResponse>.Failure(EErrorCategory.ExternalService, "InvalidResponse", "پاسخ نامعتبر از سرویس داخلی");

            return result;
        }
        catch (Exception ex)
        {
            return MapException<TResponse>(ex, ct);
        }
    }

    private async Task<TResponse> SendExternalAsync<TResponse>(
        HttpMethod method,
        string url,
        Dictionary<string, string>? headers,
        HttpContent? content,
        CancellationToken ct)
    {
        using var response = await SendCoreAsync(httpClient, method, url, headers, content, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                string.IsNullOrWhiteSpace(body) ? $"External call failed with {(int)response.StatusCode}." : body,
                inner: null,
                statusCode: response.StatusCode);
        }

        return DeserializeExternal<TResponse>(body);
    }

    private static TResponse DeserializeExternal<TResponse>(string body)
    {
        if (typeof(TResponse) == typeof(string))
            return (TResponse)(object)body;

        if (string.IsNullOrWhiteSpace(body))
            return default!;

        if (typeof(TResponse) == typeof(byte[]))
            return (TResponse)(object)Encoding.UTF8.GetBytes(body);

        var data = JsonConvert.DeserializeObject<TResponse>(body);
        if (data is null)
            throw new JsonException("Unable to deserialize external response.");

        return data;
    }

    private static async Task<HttpResponseMessage> SendCoreAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        Dictionary<string, string>? headers,
        HttpContent? content,
        CancellationToken ct)
    {
        using var httpRequest = new HttpRequestMessage(method, url) { Content = content };

        if (headers is not null)
        {
            foreach (var header in headers)
                httpRequest.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        return await client.SendAsync(httpRequest, ct);
    }

    private static StringContent ToJsonContent<TRequest>(TRequest request) =>
        new(JsonConvert.SerializeObject(request), Encoding.UTF8, "application/json");

    private static Result<TResponse> MapException<TResponse>(Exception ex, CancellationToken ct) =>
        ex switch
        {
            TaskCanceledException when !ct.IsCancellationRequested =>
                Result<TResponse>.Failure(EErrorCategory.ExternalService, "Timeout", "عدم پاسخ دهی سرویس استعلام"),
            TaskCanceledException =>
                Result<TResponse>.Failure(EErrorCategory.ExternalService, "Cancelled", "لغو درخواست توسط کاربر"),
            HttpRequestException =>
                Result<TResponse>.Failure(EErrorCategory.ExternalService, "Failed", "خطا"),
            JsonException =>
                Result<TResponse>.Failure(EErrorCategory.ExternalService, "InvalidResponse", "خطا در پردازش پاسخ"),
            _ => Result<TResponse>.Failure(EErrorCategory.ExternalService, "Failed", "خطا")
        };
}
