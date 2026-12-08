using System.Net;
using System.Net.Http.Headers;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>One HTTP answer: the status, the <see cref="ApiResult{T}"/> body (when there is one) and the headers.</summary>
public sealed record ApiResponse<T>(HttpStatusCode Status, ApiResult<T>? Body, HttpResponseHeaders Headers)
{
    /// <summary>Asserts 200 with a successful result and returns its data.</summary>
    public T ShouldSucceed()
    {
        Status.Should().Be(HttpStatusCode.OK, "the API answered {0}", Body?.Error?.Code);
        Body!.IsSuccess.Should().BeTrue();
        return Body.Data!;
    }

    /// <summary>Asserts the status and, when given, the error code of a failed result.</summary>
    public ApiResponse<T> ShouldFail(HttpStatusCode status, string? code = null)
    {
        Status.Should().Be(status);
        if (code is null)
            return this;

        Body!.IsSuccess.Should().BeFalse();
        Body.Error!.Code.Should().Be(code);
        return this;
    }
}
