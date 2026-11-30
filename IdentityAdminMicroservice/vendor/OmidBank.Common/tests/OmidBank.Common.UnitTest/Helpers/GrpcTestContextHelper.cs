using Grpc.Core;
using Grpc.Core.Testing;

namespace OmidBank.Common.UnitTest.Helpers;

internal static class GrpcTestContextHelper
{
    public static ServerCallContext Create() =>
        TestServerCallContext.Create(
            method: "/test/m",
            host: "localhost",
            deadline: DateTime.UtcNow.AddMinutes(1),
            requestHeaders: new Metadata(),
            cancellationToken: CancellationToken.None,
            peer: "peer",
            authContext: null,
            contextPropagationToken: null,
            writeHeadersFunc: _ => Task.CompletedTask,
            writeOptionsGetter: () => new WriteOptions(),
            writeOptionsSetter: _ => { });
}
