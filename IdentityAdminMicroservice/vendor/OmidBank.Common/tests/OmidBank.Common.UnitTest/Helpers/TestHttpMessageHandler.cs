using System.Net;

namespace OmidBank.Common.UnitTest.Helpers;

internal sealed class TestHttpMessageHandler : HttpMessageHandler
{
    public Func<HttpRequestMessage, HttpResponseMessage>? Responder { get; set; }
    public Exception? ExceptionToThrow { get; set; }
    public HttpRequestMessage? LastRequest { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        if (ExceptionToThrow is not null)
            throw ExceptionToThrow;

        var response = Responder?.Invoke(request)
                       ?? new HttpResponseMessage(HttpStatusCode.OK)
                       {
                           Content = new StringContent("{}")
                       };
        return Task.FromResult(response);
    }
}
