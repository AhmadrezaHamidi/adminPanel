using OmidBank.Common.Models.Read.Results;

namespace OmidBank.Common.Helper.Http;

public interface IHttpHelper
{
    // Internal microservices — peer returns Result<TResponse> envelope
    Task<Result<TResponse>> GetAsync<TResponse>(string url, Dictionary<string, string>? headers, CancellationToken ct);

    Task<Result<TResponse>> PostAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct);

    Task<Result<TResponse>> PutAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct);

    Task<Result<TResponse>> PatchAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct);

    Task<Result<TResponse>> DeleteAsync<TResponse>(string url, Dictionary<string, string>? headers, CancellationToken ct);

    Task<Result<TResponse>> DeleteAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct);

    // External parties — raw peer payload, any TResponse (no Result envelope)
    Task<TResponse> GetExternalAsync<TResponse>(string url, Dictionary<string, string>? headers, CancellationToken ct);

    Task<TResponse> PostExternalAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct);

    Task<TResponse> PutExternalAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct);

    Task<TResponse> PatchExternalAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct);

    Task<TResponse> DeleteExternalAsync<TResponse>(string url, Dictionary<string, string>? headers, CancellationToken ct);

    Task<TResponse> DeleteExternalAsync<TRequest, TResponse>(string url, Dictionary<string, string>? headers, TRequest request, CancellationToken ct);

    /// <summary>
    /// Sends a caller-built body (JSON, form, or multipart) through the resilient client.
    /// <paramref name="clientName"/> selects a named client, such as the Tosan client that carries a certificate.
    /// </summary>
    Task<ExternalHttpResult> SendExternalAsync(
        HttpMethod method,
        string url,
        Dictionary<string, string>? headers,
        HttpContent? content,
        CancellationToken ct,
        string? clientName = null) =>
        throw new NotSupportedException();
}
