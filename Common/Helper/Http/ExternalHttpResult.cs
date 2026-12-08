namespace OmidBank.Common.Helper.Http;

/// <summary>Status, body, and headers of one external call. Failure responses are returned, not thrown.</summary>
public sealed record ExternalHttpResult(
    int StatusCode,
    string Body,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Headers)
{
    public bool IsSuccess => StatusCode is >= 200 and <= 299;
}
