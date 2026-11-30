using FluentAssertions;
using System.Net.WebSockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using OmidBank.Common.Observability.Middlewares;

namespace OmidBank.Common.UnitTest;

public sealed class WebSocketMiddlewareCoverageTests
{
    [Fact]
    public async Task Request_summary_short_circuits_real_websocket_requests()
    {
        var hit = false;
        var host = await new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.Configure(app =>
                {
                    app.UseWebSockets();
                    app.Use((RequestDelegate next) => context =>
                        new RequestSummaryMiddleware(
                            next,
                            NullLogger<RequestSummaryMiddleware>.Instance,
                            new TestHostEnvironment()).Invoke(context));
                    app.Run(async context =>
                    {
                        hit = true;
                        if (context.WebSockets.IsWebSocketRequest)
                        {
                            var socket = await context.WebSockets.AcceptWebSocketAsync();
                            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
                        }
                    });
                });
            })
            .StartAsync();

        using (host)
        {
            var wsClient = host.GetTestServer().CreateWebSocketClient();
            using var socket = await wsClient.ConnectAsync(new Uri("ws://localhost/"), CancellationToken.None);
            hit.Should().BeTrue();
        }
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "test";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
